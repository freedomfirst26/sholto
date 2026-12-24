namespace Sholto.App.Transitions;

/// <summary>Where a followed set list leaves its next join for the phrase transition. It starts nothing: the conductor looks here
/// when the DJ queues a transition. App thread only.</summary>
public interface IPlannedJoins
{
    /// <summary>The join planned into <paramref name="deck"/>; null when there is none, and always while set lists are off.</summary>
    PlannedJoin? Into(int deck);

    /// <summary>The join the DJ would queue next; null when there is none. It replaces the one before.</summary>
    void Offer(PlannedJoin? join);
}
