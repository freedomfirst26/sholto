using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>A set list's join, handed to the transition editor.</summary>
/// <param name="Songs">The two songs, for the heading.</param>
/// <param name="Settings">The length and stems the join has now.</param>
/// <param name="LengthBars">How many bars that length is; with Auto, what Auto gives.</param>
/// <param name="Apply">Takes what the DJ applied.</param>
public sealed record JoinEdit(string Songs, TransitionSettings Settings, int LengthBars, Action<TransitionSettings> Apply);
