using Sholto.Data.Messaging;

namespace Sholto.Data.SetLists;

/// <summary>Where the playing set stands. State, a singleton (slot 0).</summary>
/// <param name="BarsToGo">Bars to the join while it is ahead, bars left in it while it runs.</param>
public readonly record struct SetPlayChanged(Guid SetListId, SetPlayStage Stage, SetPlayReason Reason,
    Guid CurrentEntryId, int CurrentDeck, Guid NextEntryId, int NextDeck, int BarsToGo) : IStateEvent
{
    public int Slot => 0;
}
