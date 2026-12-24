namespace Sholto.Data.Transitions;

/// <summary>What a blend lets through on one deck. The levels are caps on the DJ's own EQ knobs, 0 (off) to 1
/// (untouched); a stem that is false is silent for the transition. They only ever take sound away.</summary>
public readonly record struct TransitionDeckSettings(
    bool Drums, bool Vocals, bool Instrumental, double Low, double Mid, double High);
