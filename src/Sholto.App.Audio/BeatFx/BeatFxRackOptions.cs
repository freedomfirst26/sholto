namespace Sholto.App.Audio.BeatFx;

/// <summary>The sound of the Beat FX rack and its Reverb, Flanger and Filter effects. Read once, when a deck's chain is
/// built; never on the audio thread.</summary>
public sealed class BeatFxRackOptions
{
    /// <summary>How long the rack keeps running after Beat FX is switched off, in seconds, so echo and reverb tails ring
    /// out. After it the rack stops working and the deck's sound passes through untouched.</summary>
    public double TailSeconds { get; set; } = 8.0;

    /// <summary>Shortest reverb decay (time to fall 60 dB), in seconds, whatever the beats and tempo.</summary>
    public double ReverbMinSeconds { get; set; } = 0.3;

    /// <summary>Longest reverb decay (time to fall 60 dB), in seconds, whatever the beats and tempo.</summary>
    public double ReverbMaxSeconds { get; set; } = 12.0;

    /// <summary>How much the reverb darkens as it decays, 0 (bright) to 1 (dull).</summary>
    public double ReverbDamping { get; set; } = 0.4;

    /// <summary>Level of the reverb tail added to the dry sound, before the Beat FX LEVEL/DEPTH mix.</summary>
    public double ReverbWetGain { get; set; } = 0.35;

    /// <summary>Gain of the sound fed into the reverb's comb bank. Sets how loud the tail is against the dry sound.</summary>
    public double ReverbInputGain { get; set; } = 0.1;

    /// <summary>The flanger's shortest delay, in milliseconds (the top of its sweep).</summary>
    public double FlangerMinDelayMs { get; set; } = 0.3;

    /// <summary>The flanger's longest delay, in milliseconds (the bottom of its sweep).</summary>
    public double FlangerMaxDelayMs { get; set; } = 4.0;

    /// <summary>How much of the flanger's delayed sound is fed back into it, 0..&lt;1. Higher sounds more metallic.</summary>
    public double FlangerFeedback { get; set; } = 0.5;

    /// <summary>Resonance (Q) of the Filter sweep's low-pass.</summary>
    public double FilterResonance { get; set; } = 1.5;

    /// <summary>Lowest cutoff of the Filter sweep, in Hz (the middle of each cycle).</summary>
    public double FilterMinHz { get; set; } = 150.0;

    /// <summary>Highest cutoff of the Filter sweep, in Hz (the start and end of each cycle).</summary>
    public double FilterMaxHz { get; set; } = 10000.0;
}
