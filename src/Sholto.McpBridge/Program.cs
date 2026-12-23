using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Sholto.McpBridge.Connection;
using Sholto.McpBridge.Relay;
using Sholto.McpBridge.Serving;

namespace Sholto.McpBridge;

/// <summary>Entry point and composition root of sholto-mcp. Standard output belongs to the protocol, so every
/// diagnostic goes to standard error.</summary>
public sealed class Program
{
    public static async Task<int> Main(string[] args)
    {
        var version = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        if (args.Contains("--version"))
        {
            await Console.Out.WriteLineAsync(version);
            return 0;
        }

        var options = new BridgeOptions();
        var location = new SocketLocation(
            Environment.GetEnvironmentVariable, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
        var client = new AppClient(location, options);
        var watch = new ReachabilityWatch(client, options, Console.Error);

        await using var transport = new StreamServerTransport(
            new LingeringInput(Console.OpenStandardInput(), TimeSpan.FromSeconds(options.LingerSeconds)),
            Console.OpenStandardOutput(), "sholto");
        await using var server = new BridgeServerFactory(new ToolRelay(client, location), version).Create(transport);
        using var closing = new CancellationTokenSource();

        var watching = WatchAsync();
        await server.RunAsync(); // until Claude Code closes standard input
        await closing.CancelAsync();
        await watching;
        return 0;

        async Task WatchAsync()
        {
            try
            {
                await watch.RunAsync(
                    () => server.SendNotificationAsync(
                        NotificationMethods.ToolListChangedNotification, new ToolListChangedNotificationParams(),
                        cancellationToken: closing.Token),
                    closing.Token);
            }
            catch (Exception e)
            {
                await Console.Error.WriteLineAsync($"sholto-mcp: stopped watching for Sholto: {e.Message}");
            }
        }
    }
}
