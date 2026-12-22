namespace Sholto.App.Audio.Mixing;

/// <summary>What the headphones MIX knob does to the headphone bus (ch3-4): the cue side (the cued decks, plus the master when MASTER
/// CUE is on) times <see cref="Cue"/>, plus the master mix times <see cref="Master"/>. Fully CUE is (1, 0), fully MASTER (0, 1).
/// Immutable, so the audio thread reads both gains from one reference and never sees half an update.</summary>
public sealed class HeadphoneMixGains(float cue, float master)
{
    /// <summary>Gain on the cue side, 0..1.</summary>
    public float Cue { get; } = Math.Clamp(cue, 0f, 1f);

    /// <summary>Gain on the master mix, 0..1.</summary>
    public float Master { get; } = Math.Clamp(master, 0f, 1f);
}
