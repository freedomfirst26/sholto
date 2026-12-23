using System.Text.Json;
using ModelContextProtocol.Protocol;
using Sholto.McpBridge.Connection;
using Sholto.McpBridge.Relay;
using Sholto.McpBridge.Serving;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>The switch as the assistant sees it: through the bridge's own classes, over a real socket in a temp folder.</summary>
public sealed class AssistantAccessBridgeTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("sab").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task The_tools_go_when_it_is_switched_off_and_come_back_when_it_is_switched_on()
    {
        var location = new SocketLocation(name => name == "SHOLTO_MCP_SOCKET" ? Path.Combine(_folder, "m.sock") : null, _folder);
        var relay = new ToolRelay(new AppClient(location, new BridgeOptions()), location);
        using var app = new SocketApp(location.Path);
        var all = await ListAsync(relay);
        Assert.Contains("play", all);
        Assert.DoesNotContain(all, name => name.Contains("assistant") || name.Contains("access"));

        app.Turn(false);
        Assert.Equal(["connection_status"], await ListAsync(relay));
        Assert.False(await ReachableAsync(relay));

        app.Turn(true);
        Assert.Equal(all, await ListAsync(relay));
        Assert.True(await ReachableAsync(relay));
    }

    private async Task<string[]> ListAsync(ToolRelay relay) =>
        [.. (await relay.ListAsync(TestContext.Current.CancellationToken)).Tools.Select(tool => tool.Name)];

    private async Task<bool> ReachableAsync(ToolRelay relay)
    {
        var result = await relay.CallAsync("connection_status", "{}", TestContext.Current.CancellationToken);
        return JsonElement.Parse(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text).GetProperty("reachable").GetBoolean();
    }
}
