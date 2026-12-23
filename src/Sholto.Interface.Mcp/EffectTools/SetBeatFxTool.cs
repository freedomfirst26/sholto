using System.Globalization;
using Sholto.Data.BeatFx;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.EffectTools;

/// <summary><c>set_beat_fx</c>: choose the Beat FX unit's effect, level and channel, and switch it on or off. The bus can
/// only step the effect and toggle the unit, so both are driven from the snapshot and repeat calls change nothing.</summary>
public sealed class SetBeatFxTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "set_beat_fx";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "effect": { "type": "string", "description": "Effect to select, by id: echo, reverb, flanger or filter. Left as it is when absent." },
            "on": { "type": "boolean", "description": "true switches the unit on, false switches it off. Left as it is when absent." },
            "level": { "type": "number", "minimum": 0, "maximum": 1, "description": "Wet/dry mix from 0 (dry, no effect heard) to 1 (full effect)." },
            "channel": { "type": "string", "enum": ["deck1", "deck2", "both"], "description": "Which deck the unit plays on." }
          },
          "required": [],
          "additionalProperties": false
        }
        """;

    private const string Deck1 = "deck1";
    private const string Deck2 = "deck2";
    private const string Both = "both";

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly Origin _origin = new(InterfaceIds.Mcp, Name, "call");
    private readonly string[] _channels = [Deck1, Deck2, Both];

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Set up the Beat FX unit: effect, level, channel, and on or off. Give only what should change. "
        + "The effect is set up before the unit is switched on.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var effect = arguments.TextOrNull("effect");
        var on = arguments.FlagOrNull("on");
        var level = arguments.NumberOrNull("level", 0, 1);
        var channel = arguments.ChoiceOrNull("channel", _channels);
        if (effect is null && on is null && level is null && channel is null)
            return new ToolOutcome(_replies.Error("give effect, on, level or channel"));

        if (effect is not null && !Select(effect))
        {
            var unit = _snapshot.Mix.BeatFx;
            return new ToolOutcome(_replies.Error(string.Create(CultureInfo.InvariantCulture,
                $"no Beat FX called '{effect}' (the unit has {unit.Count} effects; the current one is '{unit.EffectId}')")));
        }
        if (level is { } wet) _sender.Send(new SetBeatFxLevel(wet, _origin));
        if (channel is not null) _sender.Send(new SetBeatFxChannel(ChannelFor(channel), _origin));
        // Last, so the effect is set up before it is heard.
        if (on is { } wanted && _snapshot.Mix.BeatFx.On != wanted) _sender.Send(new ToggleBeatFx(_origin));
        return new ToolOutcome(() => _replies.Effects());
    }

    // The app publishes the new selection during each send, so the snapshot is current after every step. The catalogue
    // wraps: after Count steps with no match the unit is back on the effect it started from.
    private bool Select(string effect)
    {
        if (IsSelected(effect)) return true;
        int count = _snapshot.Mix.BeatFx.Count;
        for (int step = 1; step < count; step++)
        {
            Step();
            if (IsSelected(effect)) return true;
        }
        if (count > 1) Step();
        return false;
    }

    private void Step() => _sender.Send(new StepBeatFxSelect(1, _origin));

    private bool IsSelected(string effect) =>
        string.Equals(_snapshot.Mix.BeatFx.EffectId, effect, StringComparison.OrdinalIgnoreCase);

    private BeatFxChannel ChannelFor(string channel) => channel switch
    {
        Deck1 => BeatFxChannel.Deck1,
        Deck2 => BeatFxChannel.Deck2,
        _ => BeatFxChannel.Both,
    };
}
