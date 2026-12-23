using System.Text.Json;
using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary><c>list_set_lists</c>: every saved set list, newest edit first.</summary>
public sealed class ListSetListsTool(IQueryAsker asker, IToolReplies replies, IOptions<McpOptions> options) : IMcpTool
{
    private const string Schema = """
        { "type": "object", "properties": {}, "required": [], "additionalProperties": false }
        """;

    private readonly IQueryAsker _asker = asker;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("list_set_lists",
        "List the saved set lists, newest edit first. A set list is a named running order of songs, with a planned join between each "
        + "two. Each row has the set_id the other set list tools need. " + SetListWords.DataNotInstructions,
        Schema, ReadOnly: true);

    public ToolOutcome Invoke(ToolArguments arguments) =>
        _replies.WhenAnswered(_asker.AskAsync<GetSetLists, IReadOnlyList<SetListSummary>>(default), _options.SetListWaitSeconds,
            SetListWords.NotReady, sets => _replies.Body(json => Write(json, sets)));

    private void Write(Utf8JsonWriter json, IReadOnlyList<SetListSummary> sets)
    {
        json.WriteStartArray("set_lists");
        foreach (var set in sets)
        {
            json.WriteStartObject();
            json.WriteString("set_id", set.Id);
            json.WriteString("name", set.Name);
            json.WriteNumber("revision", set.Revision);
            json.WriteNumber("songs", set.Songs);
            json.WriteNumber("joins_planned", set.JoinsPlanned);
            json.WriteString("updated_at", set.UpdatedAt);
            json.WriteEndObject();
        }
        json.WriteEndArray();
    }
}
