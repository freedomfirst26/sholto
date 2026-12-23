namespace Sholto.App.SetLists;

/// <summary>Tunables of set lists: limits, when a join needs a look, and how a set plays.</summary>
public sealed class SetListOptions
{
    /// <summary>The most songs one set may hold.</summary>
    public int MaxSongs { get; set; } = 100;
    public int MaxNameLength { get; set; } = 100;
    public int MaxNoteLength { get; set; } = 200;
    public int MinLengthBars { get; set; } = 1;
    public int MaxLengthBars { get; set; } = 64;

    /// <summary>How far the incoming song's tempo may be shifted: the deck's default fader range.</summary>
    public double MaxTempoChangePercent { get; set; } = 6;

    /// <summary>How far a saved bar may lie from its saved time before the join needs a check: one beat and a hair.</summary>
    public double JoinMovedToleranceBars { get; set; } = 0.26;

    /// <summary>The share a song's BPM may change since the join was saved before the join needs a check.</summary>
    public double BpmChangedFraction { get; set; } = 0.005;

    /// <summary>How many song profiles are kept in memory.</summary>
    public int ProfileCacheSize { get; set; } = 200;

    /// <summary>How many song profiles are worked out at once.</summary>
    public int ProfileParallelism { get; set; } = 4;

    /// <summary>How many bars before the leave bar the player arms the join.</summary>
    public int ArmBars { get; set; } = 16;

    /// <summary>How long the outgoing deck must have been stopped before the song after next is loaded there.</summary>
    public double LoadAfterStoppedSec { get; set; } = 5;

    /// <summary>Over how many bars the incoming song settles back to its own tempo after a join.</summary>
    public int SettleBars { get; set; } = 16;
}
