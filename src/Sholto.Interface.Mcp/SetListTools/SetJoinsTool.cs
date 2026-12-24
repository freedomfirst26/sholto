using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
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
                  "leave_bar": { "type": "integer", "minimum": 0, "description": "The bar of the outgoing song where the incoming one starts to be heard: the IN marker." },
                  "enter_bar": { "type": "integer", "minimum": 0, "description": "The bar of the incoming song that plays at that moment." },
                  "length": { "type": "string", "enum": ["auto", "4", "8", "16", "32"], "description": "Bars from IN to the OUT marker, by when the DJ should have finished the mix. auto lets Sholto pick the one where both songs' phrases finish together. Default auto." },
                  "stem_move": { "type": "string", "enum": ["switch", "ride"], "description": "How the stems named below move. switch: out_stems go off at IN, in_stems come on at OUT. ride: they fade evenly from IN to OUT. Default switch." },
                  "out_stems": { "type": "array", "maxItems": 3, "items": { "type": "string", "enum": ["drums", "vocals", "instrumental"] }, "description": "Stems that leave the outgoing song during the join. Default none." },
                  "in_stems": { "type": "array", "maxItems": 3, "items": { "type": "string", "enum": ["drums", "vocals", "instrumental"] }, "description": "Stems of the incoming song that arrive during the join instead of being there from the start. Default none." },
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
    private readonly string[] _lengths = ["auto", "4", "8", "16", "32"];
    private readonly string[] _moves = ["switch", "ride"];
    private readonly string[] _stems = ["drums", "vocals", "instrumental"];

    public ToolDescriptor Descriptor { get; } = new("set_joins",
        "Plan how songs of a set list hand over to the next: each join needs leave_bar and enter_bar, or clear: true. "
        + SetListWords.Bars + " Nothing happens by itself: when the DJ queues the next song (SHIFT + PLAY), Sholto starts it on its bar, in time "
        + "and in tempo, shows the IN and OUT markers and moves the stems you name. Volume, crossfader, EQ and filter are always the DJ's. Both songs must be analysed. All the joins are saved, or none; a stale revision "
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
        if (join.Flag("clear")) return new SetJoinDraft(from, true, 0, 0, default, "");
        return new SetJoinDraft(from, false,
            join.Whole("leave_bar", 0, int.MaxValue),
            join.Whole("enter_bar", 0, int.MaxValue),
            new TransitionSettings(
                join.ChoiceOrNull("length", _lengths) is { } length && length != "auto"
                    ? (TransitionLength)int.Parse(length, CultureInfo.InvariantCulture)
                    : TransitionLength.Auto,
                join.ChoiceOrNull("stem_move", _moves) == "ride" ? TransitionStemMove.Ride : TransitionStemMove.Switch,
                Staying(join, "out_stems"), Staying(join, "in_stems")),
            join.TextOrNull("note") ?? "");
    }

    /// <summary>The stems that are not named stay.</summary>
    private TransitionDeckSettings Staying(ToolArguments join, string name)
    {
        var moving = join.Choices(name, _stems);
        return new TransitionDeckSettings(!moving.Contains("drums"), !moving.Contains("vocals"), !moving.Contains("instrumental"));
    }
}
