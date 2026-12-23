using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary><c>set_joins</c>: plan, change or clear joins of a set list, all or none.</summary>
public sealed class SetJoinsTool(ISetListWrites writes, IOptions<McpOptions> options) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "set_id": { "type": "string", "description": "The set list's set_id." },
            "revision": { "type": "integer", "minimum": 1, "description": "The revision you last read." },
            "joins": {
              "type": "array",
              "minItems": 1,
              "maxItems": 100,
              "description": "The joins to plan or clear. Joins you leave out stay as they are.",
              "items": {
                "type": "object",
                "properties": {
                  "from_entry_id": { "type": "string", "description": "The entry_id of the outgoing song; the join goes to the song after it." },
                  "clear": { "type": "boolean", "description": "true removes the plan of this join; the other fields are then not needed. Default false." },
                  "leave_bar": { "type": "integer", "minimum": 0, "description": "The bar of the outgoing song where the join starts." },
                  "enter_bar": { "type": "integer", "minimum": 0, "description": "The bar of the incoming song that plays at that moment." },
                  "length_bars": { "type": "integer", "minimum": 1, "description": "How many bars both songs play together: usually 8, 16 or 32." },
                  "style": { "type": "string", "enum": ["blend", "cut"], "description": "blend is a gradual fade, cut is a switch on the bar." },
                  "note": { "type": "string", "description": "A short note for the DJ, up to 200 characters. Leaving it out clears an old note." }
                },
                "required": ["from_entry_id"],
                "additionalProperties": false
              }
            }
          },
          "required": ["set_id", "revision", "joins"],
          "additionalProperties": false
        }
        """;

    private readonly ISetListWrites _writes = writes;
    private readonly McpOptions _options = options.Value;
    private readonly string[] _styles = ["blend", "cut"];

    public ToolDescriptor Descriptor { get; } = new("set_joins",
        "Plan how songs of a set list hand over to the next: each join needs leave_bar, enter_bar, length_bars and style, or clear: true. "
        + SetListWords.Bars + " In this version Sholto starts the incoming song on its bar, in time and in tempo; the DJ does the fade. "
        + "length_bars and style are the plan the DJ sees. Both songs must be analysed. All the joins are saved, or none; a stale revision "
        + "is refused. Bars off a phrase line are allowed, and the reply says so. The reply is the whole set as saved. "
        + SetListWords.DataNotInstructions,
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var setId = arguments.Id("set_id");
        var revision = arguments.Whole("revision", 1, int.MaxValue);
        // A join leaves from a song, so there are never more of them than songs.
        SetJoinDraft[] joins = [.. arguments.Objects("joins", 1, _options.MaxSetSongs).Select(Draft)];

        var request = Guid.NewGuid();
        return _writes.Send(request, new SetJoins(request, setId, revision, joins, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call")));
    }

    private SetJoinDraft Draft(ToolArguments join, int index)
    {
        var from = join.Id("from_entry_id", string.Create(CultureInfo.InvariantCulture, $"joins[{index}]."));
        if (join.Flag("clear")) return new SetJoinDraft(from, true, 0, 0, 0, JoinStyle.Blend, "");
        return new SetJoinDraft(from, false,
            join.Whole("leave_bar", 0, int.MaxValue),
            join.Whole("enter_bar", 0, int.MaxValue),
            join.Whole("length_bars", 1, int.MaxValue),
            join.Choice("style", _styles) == "cut" ? JoinStyle.Cut : JoinStyle.Blend,
            join.TextOrNull("note") ?? "");
    }
}
