using Sholto.Data.Loops;

namespace Sholto.App.Decks.Loops;

/// <summary>A deck's manual loop: LOOP IN / LOOP OUT, RELOOP and the IN / OUT ADJUST jog mode. Drives the deck's
/// loop engine and publishes <see cref="DeckLoopEditChanged"/> (the pending loop-in and the edge being adjusted).
/// All members run on the app thread.</summary>
public interface IManualLoopControl
{
    /// <summary>LOOP IN: with no loop running, set (or move) the pending loop-in at the playhead; with a loop
    /// running, move its loop-in to the playhead.</summary>
    void PressIn(int deck);

    /// <summary>LOOP OUT: with a pending loop-in, engage the loop from it to the playhead; with a loop running,
    /// move its loop-out to the playhead. The deck jumps back one loop length when it is already past the new
    /// loop-out, so the loop wraps at once.</summary>
    void PressOut(int deck);

    /// <summary>RELOOP: with no loop running, re-engage the deck's last loop of this track and jump to its start;
    /// with a loop running, jump to its start.</summary>
    void Reloop(int deck);

    /// <summary>RELOOP / EXIT on one button: end the running loop; with none running, the same as
    /// <see cref="Reloop"/>.</summary>
    void ReloopOrExit(int deck);

    /// <summary>IN ADJUST / OUT ADJUST on or off (only with a loop running): the same edge again ends it, the other
    /// edge switches to it.</summary>
    void ToggleAdjust(int deck, LoopEdge edge);

    /// <summary>Move one edge of the running loop to <paramref name="sec"/> (a screen drag); snapped when snapping
    /// is on.</summary>
    void MoveEdge(int deck, LoopEdge edge, double sec);

    /// <summary>A jog tick while adjusting: moves the adjusted edge. True when the tick was used (the deck is
    /// adjusting), so the platter must not scratch or seek with it.</summary>
    bool TryAdjust(int deck, int jogDelta);

    /// <summary>True while the deck is in IN ADJUST or OUT ADJUST.</summary>
    bool IsAdjusting(int deck);
}
