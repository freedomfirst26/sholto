namespace Sholto.Data.Transitions;

/// <summary>What the DJ asks of a phrase transition: its <paramref name="Length"/>, how the picked stems move
/// (<paramref name="StemMove"/>), and which stems stay on the outgoing deck (<paramref name="Out"/>) and are there from
/// the start on the incoming one (<paramref name="In"/>).</summary>
public readonly record struct TransitionSettings(
    TransitionLength Length, TransitionStemMove StemMove, TransitionDeckSettings Out, TransitionDeckSettings In);
