using Sholto.McpBridge.Connection;
using Sholto.McpBridge.Serving;

namespace Sholto.McpBridge.Relay;

/// <summary>Asks for the tool list every few seconds and compares the names with the last ones. It starts from "no
/// tools", so an app already running at the first look is reported once: the client may have listed before it came up.</summary>
/// <param name="errors">Standard error: standard output belongs to the protocol.</param>
public sealed class ReachabilityWatch(IAppClient client, BridgeOptions options, TextWriter errors) : IReachabilityWatch
{
    private readonly IAppClient _client = client;
    private readonly BridgeOptions _options = options;
    private readonly TextWriter _errors = errors;

    public async Task RunAsync(Func<Task> listChanged, CancellationToken cancel)
    {
        var last = "";
        try
        {
            while (true)
            {
                await Task.Delay(TimeSpan.FromSeconds(_options.WatchSeconds), cancel).ConfigureAwait(false);
                var reply = await _client.ListAsync(cancel).ConfigureAwait(false);
                var now = string.Join(',', (reply.Tools ?? []).Select(tool => tool.Name));
                if (now == last)
                    continue;

                last = now;
                await NotifyAsync(listChanged).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            // The bridge is closing.
        }
    }

    private async Task NotifyAsync(Func<Task> listChanged)
    {
        try
        {
            await listChanged().ConfigureAwait(false);
        }
        catch (Exception e)
        {
            await _errors.WriteLineAsync($"sholto-mcp: could not announce the new tool list: {e.Message}").ConfigureAwait(false);
        }
    }
}
