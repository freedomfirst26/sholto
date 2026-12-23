using System.IO.Pipelines;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Sholto.McpBridge.Connection;
using Sholto.McpBridge.Relay;
using Sholto.McpBridge.Serving;
using Sholto.McpBridge.Tests.Doubles;

namespace Sholto.McpBridge.Tests.Serving;

public sealed class BridgeServerTests
{
    [Theory]
    [InlineData(null)]          // whatever this SDK's client negotiates first
    [InlineData("2025-06-18")]  // the initialize handshake
    public async Task A_client_lists_and_calls_through_the_server(string? protocol)
    {
        var cancel = TestContext.Current.CancellationToken;
        var app = new FakeAppClient(FakeAppClient.Listing("play")) { CallReply = new AppReply(true, null, false, """{"x":1}""", null) };
        Pipe toServer = new(), toClient = new();
        await using var transport = new StreamServerTransport(toServer.Reader.AsStream(), toClient.Writer.AsStream());
        await using var server = new BridgeServerFactory(new ToolRelay(app, new FixedLocation("/run/x.sock")), "1.2.3").Create(transport);
        var serving = server.RunAsync(cancel);

        await using (var client = await McpClient.CreateAsync(
            new StreamClientTransport(toServer.Writer.AsStream(), toClient.Reader.AsStream()),
            new McpClientOptions { ProtocolVersion = protocol }, cancellationToken: cancel))
        {
            Assert.Equal(("sholto", "1.2.3"), (client.ServerInfo?.Name, client.ServerInfo?.Version));
            Assert.True(client.ServerCapabilities.Tools?.ListChanged);
            Assert.StartsWith("Drives the Sholto DJ app", client.ServerInstructions);

            var tools = await client.ListToolsAsync(cancellationToken: cancel);
            Assert.Equal(["connection_status", "play"], tools.Select(tool => tool.Name));

            var result = await client.CallToolAsync("play", new Dictionary<string, object?> { ["deck"] = 2 }, cancellationToken: cancel);
            Assert.Equal(("play", """{"deck":2}"""), Assert.Single(app.Calls));
            Assert.Equal("""{"x":1}""", Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text);

            var announced = new TaskCompletionSource();
            await using var handler = client.RegisterNotificationHandler(NotificationMethods.ToolListChangedNotification, (_, _) =>
            {
                announced.TrySetResult();
                return ValueTask.CompletedTask;
            });
            await server.SendNotificationAsync(
                NotificationMethods.ToolListChangedNotification, new ToolListChangedNotificationParams(), cancellationToken: cancel);
            await announced.Task.WaitAsync(TimeSpan.FromSeconds(10), cancel);
        }

        await toServer.Writer.CompleteAsync(); // standard input closes: the server ends by itself
        await serving.WaitAsync(TimeSpan.FromSeconds(10), cancel);
    }
}
