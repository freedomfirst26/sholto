using System.Net.Sockets;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Extensions.Options;
using Sholto.Data.Logging;
using Sholto.Interface.Mcp.Endpoint;
using Sholto.Interface.Mcp.Tests.Tooling;
using Sholto.Interface.Mcp.Tooling;
using Sholto.Interface.Mcp.Wire;

namespace Sholto.Interface.Mcp.Tests.Endpoint;

/// <summary>The endpoint over real Unix sockets.</summary>
[SupportedOSPlatform("linux")]
public sealed class SocketEndpointTests : IDisposable
{
    private const string ListLine = """{"v":1,"op":"list"}""" + "\n";
    private const string PlayLine = """{"v":1,"op":"call","name":"play","arguments":{"deck":2}}""" + "\n";
    private const string CouldNotOpen = "The connection could not be opened. Sholto's log says why.";
    private const string ListReply =
        """{"v":1,"ok":true,"tools":[{"name":"play","description":"","inputSchema":{},"readOnly":false,"destructive":false}]}""";

    // Kept short: a Unix socket path holds at most 108 bytes.
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "smcp-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly RecordingLogFactory _logs = new();
    private readonly FakeToolRunner _runner = new();
    private readonly McpOptions _options = new();
    private readonly List<SocketEndpoint> _endpoints = [];

    public SocketEndpointTests() => _options.SocketPath = Path.Combine(_folder, "m.sock");

    public void Dispose()
    {
        foreach (var endpoint in _endpoints)
            endpoint.Dispose();
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task A_list_request_returns_the_catalog()
    {
        Started();

        Assert.Equal(ListReply, await AskAsync(ListLine));
    }

    [Fact]
    public async Task A_call_reaches_the_runner_and_returns_its_result()
    {
        _runner.Answer = () => Task.FromResult(new ToolResult(false, """{"x":1}"""));
        Started();

        var reply = await AskAsync(PlayLine);

        Assert.Equal("""{"v":1,"ok":true,"isError":false,"result":{"x":1}}""", reply);
        var call = Assert.Single(_runner.Calls);
        Assert.Equal("play", call.Name);
        Assert.Equal(2, call.Arguments.GetProperty("deck").GetInt32());
    }

    [Fact]
    public async Task A_runner_that_throws_gets_a_failure_and_the_next_client_is_served()
    {
        _runner.Answer = () => throw new InvalidOperationException("boom");
        Started();

        Assert.Equal("""{"v":1,"ok":false,"error":"Sholto could not answer: boom"}""", await AskAsync(PlayLine));
        Assert.Equal(ListReply, await AskAsync(ListLine));
    }

    [Fact]
    public async Task Bytes_that_are_not_json_get_a_failure_and_the_next_client_is_served()
    {
        Started();

        Assert.Equal("""{"v":1,"ok":false,"error":"request is not JSON"}""", await AskAsync("\u0001\u0002 nonsense\n"));
        Assert.Equal(ListReply, await AskAsync(ListLine));
    }

    [Fact]
    public async Task A_line_over_the_limit_gets_a_failure()
    {
        _options.MaxRequestBytes = 1024;
        Started();

        Assert.Equal("""{"v":1,"ok":false,"error":"request is larger than 1024 bytes"}""", await AskAsync(new string('x', 4096)));
    }

    [Fact]
    public async Task A_client_still_writing_a_huge_line_can_read_the_failure()
    {
        Started();

        Assert.Equal("""{"v":1,"ok":false,"error":"request is larger than 1048576 bytes"}""",
            await AskAsync(new string('x', 2 << 20) + "\n"));
        Assert.Equal(ListReply, await AskAsync(ListLine));
    }

    [Fact]
    public async Task A_line_of_exactly_the_limit_is_served()
    {
        _options.MaxRequestBytes = ListLine.Length - 1;
        Started();

        Assert.Equal(ListReply, await AskAsync(ListLine));
    }

    [Fact]
    public async Task A_stale_socket_file_is_replaced()
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(_options.SocketPath, "", TestContext.Current.CancellationToken);

        Started();

        Assert.Equal(ListReply, await AskAsync(ListLine));
    }

    [Fact]
    public async Task A_live_socket_is_not_stolen()
    {
        Started();
        var second = Endpoint();
        Assert.Equal("Another open Sholto has the connection. Close it, then turn this off and on again.", second.Start());

        Assert.Contains(_logs.Lines, line => line.Level == LogLevel.Warn && line.Message.Contains("already listening"));
        Assert.Equal(ListReply, await AskAsync(ListLine));

        second.Dispose();
        Assert.True(File.Exists(_options.SocketPath));
        Assert.Equal(ListReply, await AskAsync(ListLine));
    }

    [Fact]
    public void The_folder_and_socket_are_private()
    {
        Directory.CreateDirectory(_folder);
        File.SetUnixFileMode(_folder, (UnixFileMode)0b111_101_101);

        Started();

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute, File.GetUnixFileMode(_folder));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(_options.SocketPath));
    }

    [Fact]
    public async Task A_silent_client_is_dropped()
    {
        _options.ReadTimeoutSeconds = 0.2;
        Started();
        using var limit = Limit(seconds: 2);
        using var client = await ConnectAsync(limit.Token);

        Assert.Equal(0, await client.ReceiveAsync(new byte[1], SocketFlags.None, limit.Token));
    }

    [Fact]
    public async Task Dispose_closes_a_connection_whose_call_is_still_running()
    {
        var called = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _runner.Answer = () =>
        {
            called.SetResult();
            return new TaskCompletionSource<ToolResult>().Task;
        };
        var endpoint = Started();
        using var limit = Limit();
        using var client = await ConnectAsync(limit.Token);
        await client.SendAsync(Encoding.UTF8.GetBytes(PlayLine), SocketFlags.None, limit.Token);
        await called.Task.WaitAsync(limit.Token);

        endpoint.Dispose();

        Assert.Equal(0, await client.ReceiveAsync(new byte[1], SocketFlags.None, limit.Token));
    }

    [Fact]
    public void Dispose_removes_the_socket_file()
    {
        var endpoint = Started();
        Assert.True(File.Exists(_options.SocketPath));

        endpoint.Dispose();
        endpoint.Dispose();

        Assert.False(File.Exists(_options.SocketPath));
        Assert.DoesNotContain(_logs.Lines, line => line.Level is LogLevel.Warn or LogLevel.Error);
    }

    [Fact]
    public void Dispose_without_start_does_nothing()
    {
        Endpoint().Dispose();

        Assert.Empty(_logs.Lines);
    }

    [Fact]
    public void An_empty_socket_path_does_not_listen()
    {
        _options.SocketPath = "";

        Assert.NotNull(Endpoint().Start());

        var line = Assert.Single(_logs.Lines);
        Assert.Equal(new LoggedLine("Mcp", LogLevel.Warn, "MCP socket path is empty; not listening"), line);
    }

    [Fact]
    public void A_path_that_cannot_be_bound_is_logged_and_not_thrown()
    {
        _options.SocketPath = Path.Combine(_folder, new string('x', 200));

        Assert.Equal(CouldNotOpen, Endpoint().Start());

        Assert.Equal(LogLevel.Error, Assert.Single(_logs.Lines).Level);
    }

    [Fact]
    public void A_folder_that_cannot_be_made_is_logged_and_not_thrown()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, "f"), "");
        _options.SocketPath = Path.Combine(_folder, "f", "m.sock");

        Assert.Equal(CouldNotOpen, Endpoint().Start());

        Assert.Equal(LogLevel.Error, Assert.Single(_logs.Lines).Level);
    }

    /// <summary>As when XDG_RUNTIME_DIR names another user's folder. Nothing stops root, so root cannot run it.</summary>
    [Fact]
    public void A_folder_that_may_not_be_written_is_logged_and_not_thrown()
    {
        if (Environment.IsPrivilegedProcess) Assert.Skip("root may write anywhere");
        Directory.CreateDirectory(_folder);
        File.SetUnixFileMode(_folder, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        _options.SocketPath = Path.Combine(_folder, "sholto", "m.sock");

        Assert.Equal(CouldNotOpen, Endpoint().Start());

        File.SetUnixFileMode(_folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Assert.Equal(LogLevel.Error, Assert.Single(_logs.Lines).Level);
    }

    [Fact]
    public void A_file_that_is_not_a_socket_survives()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(_options.SocketPath, "my notes");

        var endpoint = Endpoint();
        var problem = endpoint.Start();
        endpoint.Dispose();

        Assert.Equal($"There is already a file at {_options.SocketPath}, and it is not Sholto's.", problem);
        Assert.Equal("my notes", File.ReadAllText(_options.SocketPath));
        Assert.Equal(LogLevel.Error, Assert.Single(_logs.Lines).Level);
    }

    [Fact]
    public void Listening_is_no_problem() => Assert.Null(Endpoint().Start());

    [Fact]
    public async Task The_socket_a_crashed_sholto_left_is_replaced()
    {
        Directory.CreateDirectory(_folder);
        using (var crashed = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified))
        {
            // Bound through a second name, so that closing it leaves this one behind.
            crashed.Bind(new UnixDomainSocketEndPoint(_options.SocketPath + "2"));
            File.Move(_options.SocketPath + "2", _options.SocketPath);
        }

        Assert.True(File.Exists(_options.SocketPath));
        Assert.Null(Endpoint().Start());
        Assert.Equal(ListReply, await AskAsync(ListLine));
    }

    private SocketEndpoint Endpoint()
    {
        var endpoint = new SocketEndpoint(new ToolCatalog([new StubTool("play")]), _runner, new WireCodec(),
            Options.Create(_options), _logs.Create("Mcp"));
        _endpoints.Add(endpoint);
        return endpoint;
    }

    private SocketEndpoint Started()
    {
        var endpoint = Endpoint();
        endpoint.Start();
        return endpoint;
    }

    private CancellationTokenSource Limit(double seconds = 10)
    {
        var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(seconds));
        return limit;
    }

    private async Task<Socket> ConnectAsync(CancellationToken cancel)
    {
        var client = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await client.ConnectAsync(new UnixDomainSocketEndPoint(_options.SocketPath), cancel);
        return client;
    }

    /// <summary>Sends the text and returns the one line that comes back, without its newline.</summary>
    private async Task<string?> AskAsync(string text)
    {
        using var limit = Limit();
        using var client = await ConnectAsync(limit.Token);
        await using var stream = new NetworkStream(client);
        await stream.WriteAsync(Encoding.UTF8.GetBytes(text), limit.Token);
        using var reader = new StreamReader(stream);
        return await reader.ReadLineAsync(limit.Token);
    }
}
