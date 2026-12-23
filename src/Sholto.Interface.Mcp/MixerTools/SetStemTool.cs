using Sholto.Data.Messaging;
using Sholto.Data.Stems;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.MixerTools;

/// <summary>Mutes, unmutes or levels one stem of a deck.</summary>
public sealed class SetStemTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "set_stem";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 (left) or 2 (right)." },
            "stem": { "type": "string", "enum": ["drums", "vocals", "instrumental"], "description": "The stem." },
            "muted": { "type": "boolean", "description": "true = mute the stem, false = bring it back. Leave out to keep it as it is." },
            "level": { "type": "number", "minimum": 0, "maximum": 1, "description": "The stem's level: 0 = silent, 1 = full. Leave out to keep it as it is." }
          },
          "required": ["deck", "stem"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    // In the bus's stem order: 0 drums, 1 vocals, 2 instrumental.
    private readonly string[] _stems = ["drums", "vocals", "instrumental"];

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Mute or unmute one stem of a deck's track, set its level, or both. Muting a muted stem changes nothing. The track's stems must be ready.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var stem = Array.IndexOf(_stems, arguments.Choice("stem", _stems));
        var muted = arguments.FlagOrNull("muted");
        var level = arguments.NumberOrNull("level", 0, 1);

        if (muted is null && level is null) return new ToolOutcome(_replies.Error("give muted, level or both"));
        var state = _snapshot.Deck(deck);
        if (state.Content.Analysis?.HasStems != true)
            return new ToolOutcome(_replies.Error($"deck {deck + 1} has no stems for this track"));

        var origin = new Origin(InterfaceIds.Mcp, Name, "call", deck);
        if (muted is { } wanted && state.StemMuted[stem] != wanted) _sender.Send(new ToggleStem(deck, stem, origin));
        if (level is { } value) _sender.Send(new SetStemLevel(deck, stem, value, origin));
        return new ToolOutcome(() => _replies.Deck(deck));
    }
}
