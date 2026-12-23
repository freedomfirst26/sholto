using System.Text.Json;
using ModelContextProtocol.Protocol;
using Sholto.McpBridge.Connection;
using Sholto.McpBridge.Relay;
using Sholto.McpBridge.Tests.Doubles;

namespace Sholto.McpBridge.Tests.Relay;

public sealed class ToolRelayTests
{
    private const string NotReachable =
        "Sholto is not reachable: nothing is listening on /run/x.sock. Start Sholto with \"Features\": { \"Mcp\": true } " +
        "in ~/.config/sholto/settings.json, then try again.";

    [Fact]
    public async Task With_no_app_the_list_is_only_connection_status()
    {
        var list = await Relay(new FakeAppClient(FakeAppClient.Unreachable())).ListAsync(TestContext.Current.CancellationToken);

        var tool = Assert.Single(list.Tools);
        Assert.Equal("connection_status", tool.Name);
        Assert.Equal("Says whether Sholto is running with its MCP flag on, and where the bridge is looking for it.", tool.Description);
    }

    [Fact]
    public async Task With_the_app_up_the_list_is_connection_status_plus_the_apps_tools_unchanged()
    {
        const string schema = """{"type":"object","properties":{"deck":{"enum":[1,2]}},"required":["deck"]}""";
        var app = new FakeAppClient(new AppReply(true,
            [new AppTool("get_state", "reads", schema, true, false), new AppTool("delete_hot_cue", "deletes", schema, false, true)], false, null, null));

        var list = await Relay(app).ListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["connection_status", "get_state", "delete_hot_cue"], list.Tools.Select(tool => tool.Name));
        Assert.Equal(["reads", "deletes"], list.Tools.Skip(1).Select(tool => tool.Description));
        Assert.All(list.Tools.Skip(1), tool => Assert.Equal(schema, tool.InputSchema.GetRawText()));
        Assert.Equal([true, false], list.Tools.Skip(1).Select(tool => tool.Annotations!.ReadOnlyHint!.Value));
        Assert.Equal([false, true], list.Tools.Skip(1).Select(tool => tool.Annotations!.DestructiveHint!.Value));
    }

    [Fact]
    public async Task A_call_with_no_app_listening_is_an_error_result_naming_the_socket()
    {
        var result = await Relay(new FakeAppClient(FakeAppClient.Unreachable())).CallAsync("play", "{}", TestContext.Current.CancellationToken);

        Assert.True(result.IsError);
        Assert.Equal(NotReachable, Text(result));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_call_returns_the_apps_result_text_and_error_flag(bool isError)
    {
        var app = new FakeAppClient(FakeAppClient.Listing("play")) { CallReply = new AppReply(true, null, isError, """{"x":1}""", null) };

        var result = await Relay(app).CallAsync("play", """{"deck":2}""", TestContext.Current.CancellationToken);

        Assert.Equal(("play", """{"deck":2}"""), Assert.Single(app.Calls));
        Assert.Equal(isError, result.IsError);
        Assert.Equal("""{"x":1}""", Text(result));
    }

    [Fact]
    public async Task A_failure_becomes_an_error_result_with_its_text()
    {
        var app = new FakeAppClient(FakeAppClient.Listing()) { CallReply = new AppReply(true, null, false, null, "no such op") };

        var result = await Relay(app).CallAsync("play", "{}", TestContext.Current.CancellationToken);

        Assert.True(result.IsError);
        Assert.Equal("no such op", Text(result));
    }

    [Fact]
    public async Task Connection_status_is_answered_without_calling_the_app()
    {
        var app = new FakeAppClient(FakeAppClient.Unreachable());

        var result = await Relay(app).CallAsync("connection_status", "{}", TestContext.Current.CancellationToken);

        Assert.Empty(app.Calls);
        Assert.False(result.IsError);
        using var json = JsonDocument.Parse(Text(result));
        Assert.False(json.RootElement.GetProperty("reachable").GetBoolean());
        Assert.Equal("/run/x.sock", json.RootElement.GetProperty("socket").GetString());
        Assert.Equal(0, json.RootElement.GetProperty("tools").GetInt32());
        Assert.Equal(NotReachable, json.RootElement.GetProperty("hint").GetString());
    }

    [Fact]
    public async Task Connection_status_counts_the_apps_tools()
    {
        var result = await Relay(new FakeAppClient(FakeAppClient.Listing("play", "pause")))
            .CallAsync("connection_status", "{}", TestContext.Current.CancellationToken);

        using var json = JsonDocument.Parse(Text(result));
        Assert.True(json.RootElement.GetProperty("reachable").GetBoolean());
        Assert.Equal(2, json.RootElement.GetProperty("tools").GetInt32());
    }

    private static ToolRelay Relay(FakeAppClient app) => new(app, new FixedLocation("/run/x.sock"));

    private static string Text(CallToolResult result) => Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;
}
