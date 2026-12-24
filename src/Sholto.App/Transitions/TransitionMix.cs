namespace Sholto.App.Transitions;

/// <summary>The two decks' automation gains at one moment of a transition, 0..1.</summary>
public readonly record struct TransitionMix(double OutGain, double InGain);
