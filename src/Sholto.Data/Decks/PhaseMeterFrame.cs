using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>The nudge needed to land on the nearest downbeat. <c>BeatsPerBar</c> is deck 1's bar length (4 without a grid).
/// <c>OffsetBeats</c> and <c>OffsetMs</c> are the shortest bar-phase move (within half a bar)
/// that puts <c>NudgedDeck</c> (1 or 2) on the other deck's downbeat: positive = nudge right (speed up or push forward), negative = left.
/// The sign is mirrored when the nudged deck is the right-hand one.
/// <c>Locked</c> is true while the magnet holds the decks: the meter shows green and the offset is the real residual.
/// <c>BothPlaying</c> is true while both decks are playing; the strip draws nothing otherwise (unless locked).
/// State.</summary>
public readonly record struct PhaseMeterFrame(
    int BeatsPerBar, bool HasOffset, double OffsetBeats, double OffsetMs, int NudgedDeck, bool Locked = false, bool BothPlaying = false) : IStateEvent
{
    public int Slot => 0;
}
