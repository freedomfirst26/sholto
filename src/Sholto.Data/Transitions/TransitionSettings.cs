namespace Sholto.Data.Transitions;

/// <summary>A phrase transition's shape and what each deck keeps during a blend: <paramref name="Out"/> is the
/// outgoing deck, <paramref name="In"/> the incoming one. A cut ignores both.</summary>
public readonly record struct TransitionSettings(TransitionShape Shape, TransitionDeckSettings Out, TransitionDeckSettings In);
