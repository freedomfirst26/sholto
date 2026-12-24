namespace Sholto.App.Transitions;

/// <summary>Where a phrase transition leaves and where it lands: the outgoing deck's phrase line
/// <paramref name="FromBar"/> and the incoming deck's bar <paramref name="ToBar"/> that plays on it. Bars count
/// from each deck's first downbeat.</summary>
/// <param name="FromDeck">The playing (outgoing) deck, 0 or 1.</param>
/// <param name="ToDeck">The paused (incoming) deck, 0 or 1.</param>
/// <param name="FromBar">The outgoing deck's phrase line the transition starts on.</param>
/// <param name="ToBar">The incoming deck's bar that lands on <paramref name="FromBar"/>.</param>
/// <param name="Join">The set list join the DJ queued; null for a transition planned from the phrase lines alone.</param>
public sealed record TransitionPlan(int FromDeck, int ToDeck, int FromBar, int ToBar, PlannedJoin? Join = null);
