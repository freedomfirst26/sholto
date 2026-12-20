namespace Sholto.Data;

/// <summary>"Not vocals": take the span from <see cref="StartSec"/> to <see cref="EndSec"/> (track seconds) out of the
/// deck's green vocal bars. Saved for the track, so it stays gone on the next load.</summary>
public readonly record struct EraseVocalRegion(int Deck, double StartSec, double EndSec, Origin Origin) : ICommand;
