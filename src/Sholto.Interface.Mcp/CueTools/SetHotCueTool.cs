using System.Globalization;
using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Saves a hot cue at the playhead on a free pad, and names or colours it when asked.</summary>
public sealed class SetHotCueTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "set_hot_cue";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." },
            "pad": { "type": "integer", "minimum": 1, "maximum": 8, "description": "The hot cue pad, 1 to 8. It must be empty." },
            "name": { "type": "string", "description": "A short name for the cue. Leave out for none." },
            "colour": {
              "type": "string",
              "enum": ["pink", "red", "orange", "yellow", "green", "aqua", "blue", "purple"],
              "description": "The cue's colour. Leave out for the app's default."
            }
          },
          "required": ["deck", "pad"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly string[] _colours = [.. Enum.GetNames<CueColour>().Select(colour => colour.ToLowerInvariant())];

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Save a hot cue at the deck's playhead on an empty pad, optionally with a name and a colour. " +
        "The app may snap it to the nearest beat; the reply gives the saved time. A pad that already holds a cue is refused.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var pad = arguments.Pad();
        var name = arguments.TextOrNull("name");
        var colour = arguments.ChoiceOrNull("colour", _colours);

        if (!_snapshot.Deck(deck).IsLoaded) return new ToolOutcome(_replies.Error($"deck {deck + 1} has no track loaded"));
        if (_snapshot.Deck(deck).HotCueOn(pad) is { } taken)
            return new ToolOutcome(_replies.Error(string.Create(CultureInfo.InvariantCulture,
                $"pad {pad + 1} already holds a cue at {taken.PositionSec:F1} s; delete it first or use another pad")));

        var origin = new Origin(InterfaceIds.Mcp, Name, "call", deck);
        _sender.Send(new SetHotCueAtPlayhead(deck, pad, origin));
        // The app publishes the new cue while the Command is sent, so it is already in the snapshot here.
        if ((name is not null || colour is not null) && _snapshot.Deck(deck).HotCueOn(pad) is { } made)
            _sender.Send(new UpdateHotCue(deck, pad, colour is null ? made.Colour : Enum.Parse<CueColour>(colour, ignoreCase: true), name, origin));

        return new ToolOutcome(() => _snapshot.Deck(deck).HotCueOn(pad) is { } cue
            ? _replies.Deck(deck, string.Create(CultureInfo.InvariantCulture, $"hot cue {pad + 1} set at {cue.PositionSec:F1} s"))
            : _replies.Error("the app did not set the cue; hot cues are not ready for this track yet"));
    }
}
