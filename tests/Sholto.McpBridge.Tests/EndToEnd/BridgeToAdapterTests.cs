using System.IO.Pipelines;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Sholto.Interface.Mcp.Tests.EndToEnd;
using Sholto.McpBridge.Connection;
using Sholto.McpBridge.Relay;
using Sholto.McpBridge.Serving;
using Sholto.McpBridge.Tests.Doubles;

namespace Sholto.McpBridge.Tests.EndToEnd;

/// <summary>An MCP client, as Claude Code is one, through the real bridge and socket to the real adapter and bus.</summary>
public sealed class BridgeToAdapterTests : IAsyncLifetime
{
    private readonly PumpedAdapter _app = new();
    private readonly Pipe _toServer = new();
    private readonly Pipe _toClient = new();
    private StreamServerTransport _transport = null!;
    private McpServer _server = null!;
    private McpClient _client = null!;
    private Task _serving = Task.CompletedTask;

    public async ValueTask InitializeAsync()
    {
        var location = new FixedLocation(_app.SocketPath);
        var relay = new ToolRelay(new AppClient(location, new BridgeOptions()), location);
        _transport = new StreamServerTransport(_toServer.Reader.AsStream(), _toClient.Writer.AsStream());
        _server = new BridgeServerFactory(relay, "1.2.3").Create(_transport);
        _serving = _server.RunAsync(TestContext.Current.CancellationToken);
        _client = await McpClient.CreateAsync(
            new StreamClientTransport(_toServer.Writer.AsStream(), _toClient.Reader.AsStream()),
            cancellationToken: TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
        await _toServer.Writer.CompleteAsync(); // standard input closes: the server ends by itself
        await _serving.WaitAsync(TimeSpan.FromSeconds(10));
        await _server.DisposeAsync();
        await _transport.DisposeAsync();
        _app.Dispose();
    }

    [Fact]
    public async Task Claude_side_list_and_call_reach_the_bus()
    {
        var tools = await _client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(28, tools.Count);
        Assert.Contains("connection_status", tools.Select(tool => tool.Name));

        var result = await PlayAsync();

        Assert.NotEqual(true, result.IsError);
        Assert.True(JsonElement.Parse(Text(result)).GetProperty("deck").GetProperty("playing").GetBoolean());
        Assert.Equal(1, Assert.Single(_app.Play.Received).Deck);
    }

    [Fact]
    public async Task When_the_adapter_stops_a_call_explains_and_the_list_shrinks()
    {
        _app.Stop();

        var result = await PlayAsync();

        Assert.True(result.IsError);
        Assert.StartsWith("Sholto is not reachable", Text(result));
        var tools = await _client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("connection_status", Assert.Single(tools).Name);
    }

    private async Task<CallToolResult> PlayAsync() => await _client.CallToolAsync(
        "play", new Dictionary<string, object?> { ["deck"] = 2 }, cancellationToken: TestContext.Current.CancellationToken);

    private string Text(CallToolResult result) => Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
}
