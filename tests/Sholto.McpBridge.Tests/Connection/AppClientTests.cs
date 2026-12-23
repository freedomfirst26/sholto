using System.Net.Sockets;
using Sholto.McpBridge.Connection;
using Sholto.McpBridge.Serving;
using Sholto.McpBridge.Tests.Doubles;

namespace Sholto.McpBridge.Tests.Connection;

public sealed class AppClientTests : IDisposable
{
    // Short: a Unix socket path may hold about 100 bytes.
    private readonly string _folder = Directory.CreateTempSubdirectory("smb").FullName;

    private const string ClosedByTheApp =
        "Sholto closed the connection without a reply: it was closed, or its AI assistant switch was turned off";

    private string SocketPath => Path.Combine(_folder, "s");

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task A_list_reply_becomes_tools()
    {
        using var app = new ScriptedApp(SocketPath, """{"v":1,"ok":true,"tools":[{"name":"play","description":"d","inputSchema":{"type":"object"},"readOnly":false,"destructive":false}]}""");

        var reply = await Client().ListAsync(TestContext.Current.CancellationToken);

        Assert.True(reply.Reachable);
        Assert.Null(reply.Failure);
        Assert.Equal(new AppTool("play", "d", """{"type":"object"}""", false, false), Assert.Single(reply.Tools!));
        Assert.Equal("""{"v":1,"op":"list"}""", await app.Received);
    }

    [Theory]
    [InlineData("""{"deck":2}""")]
    [InlineData("{\n  \"deck\": 2\n}")]
    public async Task A_call_sends_name_and_arguments_and_returns_the_result_text(string arguments)
    {
        using var app = new ScriptedApp(SocketPath, """{"v":1,"ok":true,"isError":false,"result":{"x":1}}""");

        var reply = await Client().CallAsync("play", arguments, TestContext.Current.CancellationToken);

        Assert.Equal("""{"v":1,"op":"call","name":"play","arguments":{"deck":2}}""", await app.Received);
        Assert.Equal(new AppReply(true, null, false, """{"x":1}""", null), reply);
    }

    [Fact]
    public async Task No_socket_file_is_unreachable_not_an_exception()
    {
        var reply = await Client().ListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(FakeAppClient.Unreachable(), reply);
    }

    [Fact]
    public async Task A_path_too_long_for_a_socket_is_unreachable()
    {
        var client = new AppClient(new FixedLocation("/tmp/" + new string('x', 200)), new BridgeOptions());

        Assert.False((await client.ListAsync(TestContext.Current.CancellationToken)).Reachable);
    }

    [Fact]
    public async Task A_socket_nobody_accepts_on_is_unreachable()
    {
        using var bound = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        bound.Bind(new UnixDomainSocketEndPoint(SocketPath)); // never listens, as a crashed Sholto leaves its file

        Assert.False((await Client().ListAsync(TestContext.Current.CancellationToken)).Reachable);
    }

    [Fact]
    public async Task A_failure_reply_is_carried()
    {
        using var app = new ScriptedApp(SocketPath, """{"v":1,"ok":false,"error":"unknown op 'x'"}""");

        var reply = await Client().ListAsync(TestContext.Current.CancellationToken);

        Assert.True(reply.Reachable);
        Assert.Equal("unknown op 'x'", reply.Failure);
    }

    [Theory]
    [InlineData("hello")]
    [InlineData("""{"v":2,"ok":true,"tools":[]}""")]
    [InlineData("""{"v":1,"ok":true}""")]
    [InlineData("[]")]
    public async Task A_reply_that_is_not_json_is_a_failure(string line)
    {
        using var app = new ScriptedApp(SocketPath, line);

        var reply = await Client().ListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new AppReply(true, null, false, null, "Sholto sent a reply that is not valid"), reply);
    }

    [Fact]
    public async Task A_reply_that_never_comes_is_a_failure()
    {
        using var app = new ScriptedApp(SocketPath, null);

        var reply = await Client(replyTimeout: 0.2).ListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new AppReply(true, null, false, null, "Sholto did not answer in time"), reply);
    }

    [Fact]
    public async Task A_connection_closed_without_a_reply_says_why()
    {
        using var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        listener.Bind(new UnixDomainSocketEndPoint(SocketPath));
        listener.Listen();

        var asked = Client().ListAsync(TestContext.Current.CancellationToken);
        using (var accepted = await listener.AcceptAsync(TestContext.Current.CancellationToken))
            await accepted.ReceiveAsync(new byte[256], SocketFlags.None, TestContext.Current.CancellationToken);

        Assert.Equal(new AppReply(true, null, false, null, ClosedByTheApp), await asked);
    }

    [Fact]
    public async Task A_connection_dropped_with_the_request_unread_says_why()
    {
        using var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        listener.Bind(new UnixDomainSocketEndPoint(SocketPath));
        listener.Listen();

        var asked = Client().ListAsync(TestContext.Current.CancellationToken);
        using (var accepted = await listener.AcceptAsync(TestContext.Current.CancellationToken))
            while (accepted.Available == 0) await Task.Delay(1, TestContext.Current.CancellationToken);

        Assert.Equal(new AppReply(true, null, false, null, ClosedByTheApp), await asked);
    }

    private AppClient Client(double replyTimeout = 10) =>
        new(new FixedLocation(SocketPath), new BridgeOptions { ReplyTimeoutSeconds = replyTimeout });
}
