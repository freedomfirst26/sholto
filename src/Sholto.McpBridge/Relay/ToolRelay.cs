using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Protocol;
using Sholto.McpBridge.Connection;

namespace Sholto.McpBridge.Relay;

/// <summary>Forwards everything to the app except <c>connection_status</c>, which it answers itself so that there is
/// always one tool that works with Sholto closed.</summary>
public sealed class ToolRelay(IAppClient client, ISocketLocation location) : IToolRelay
{
    private const string StatusTool = "connection_status";
    private const string StatusDescription =
        "Says whether Sholto is running with its AI assistant switch on, and where the bridge is looking for it.";

    private readonly IAppClient _client = client;
    private readonly ISocketLocation _location = location;

    private string NotReachable =>
        $"Sholto is not reachable: nothing is listening on {_location.Path}. Start Sholto and check that AI assistant " +
        "is on in Settings ▸ Settings…, then try again.";

    public async Task<ListToolsResult> ListAsync(CancellationToken cancel)
    {
        var reply = await _client.ListAsync(cancel).ConfigureAwait(false);
        var status = new AppTool(StatusTool, StatusDescription, """{"type":"object","properties":{}}""", ReadOnly: true, Destructive: false);
        return new ListToolsResult { Tools = [ToTool(status), .. (reply.Tools ?? []).Select(ToTool)] };
    }

    public async Task<CallToolResult> CallAsync(string name, string argumentsJson, CancellationToken cancel)
    {
        if (name == StatusTool)
            return Text(await StatusAsync(cancel).ConfigureAwait(false), isError: false);

        var reply = await _client.CallAsync(name, argumentsJson, cancel).ConfigureAwait(false);
        if (!reply.Reachable)
            return Text(NotReachable, isError: true);
        return reply.Failure is { } failure
            ? Text(failure, isError: true)
            : Text(reply.Result ?? "{}", reply.IsError);
    }

    private async Task<string> StatusAsync(CancellationToken cancel)
    {
        var reply = await _client.ListAsync(cancel).ConfigureAwait(false);
        var hint = !reply.Reachable ? NotReachable : reply.Failure ?? "Sholto is running. Call get_state to see the decks.";

        using var buffer = new MemoryStream();
        // Relaxed escaping: Claude reads this text, and the hint has an arrow and an ellipsis in it.
        using (var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            writer.WriteStartObject();
            writer.WriteBoolean("reachable", reply.Reachable);
            writer.WriteString("socket", _location.Path);
            writer.WriteNumber("tools", reply.Tools?.Count ?? 0);
            writer.WriteString("hint", hint);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private Tool ToTool(AppTool tool)
    {
        using var schema = JsonDocument.Parse(tool.InputSchema);
        return new Tool
        {
            Name = tool.Name,
            Description = tool.Description,
            InputSchema = schema.RootElement.Clone(),
            Annotations = new ToolAnnotations { ReadOnlyHint = tool.ReadOnly, DestructiveHint = tool.Destructive },
        };
    }

    private CallToolResult Text(string text, bool isError) =>
        new() { Content = [new TextContentBlock { Text = text }], IsError = isError };
}
