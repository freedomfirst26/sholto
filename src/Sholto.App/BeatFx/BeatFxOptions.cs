using Sholto.Data.BeatFx;
using Sholto.Data.Effects;

namespace Sholto.App.BeatFx;

/// <summary>The Beat FX unit's starting state and level step, supplied via the standard <c>IOptions&lt;BeatFxOptions&gt;</c>
/// pipeline. CH SELECT and LEVEL/DEPTH only send when moved, so these defaults stand until the DJ touches them; nothing is
/// saved between launches.</summary>
public sealed class BeatFxOptions
{
    /// <summary>The effect selected at launch (a catalogue id: "echo", "reverb", "flanger" or "filter").</summary>
    public string DefaultEffectId { get; set; } = DeckEffectIds.Echo;

    /// <summary>The wet/dry level at launch, 0..1.</summary>
    public double DefaultLevel { get; set; } = 0.5;

    /// <summary>How far one level nudge (the keyboard's - and =) moves the level.</summary>
    public double LevelStep { get; set; } = 0.1;

    /// <summary>The deck(s) the unit plays on at launch.</summary>
    public BeatFxChannel DefaultChannel { get; set; } = BeatFxChannel.Both;
}
