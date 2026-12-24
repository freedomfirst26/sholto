using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Loops;

namespace Sholto.Interface.Mcp.Snapshot;

/// <summary>Latest value of each per-deck state event. Plain mutable data, app thread only.</summary>
public sealed class DeckSnapshot(int deck)
{
    public int Index { get; } = deck;
    public DeckContentChanged Content { get; set; }
    public DeckFrame Frame { get; set; }
    public DeckPlayStateChanged Play { get; set; }
    public DeckTempoChanged Tempo { get; set; }
    public DeckMixChanged Volume { get; set; }
    public DeckKeyLockChanged KeyLock { get; set; }
    public DeckLoopChanged Loop { get; set; }
    public DeckCuePointChanged CuePoint { get; set; }
    public DeckSectionsChanged Sections { get; set; } = new(deck, [], default!, 0, 0, 0);
    public HotCue[] HotCues { get; set; } = [];

    /// <summary>The track's memory cues and saved loops, by start. A new array each time the app changes them. An id below
    /// zero is provisional: the library has not confirmed that point yet.</summary>
    public MemoryPoint[] MemoryPoints { get; set; } = [];

    /// <summary>0 drums, 1 vocals, 2 instrumental.</summary>
    public bool[] StemMuted { get; } = new bool[3];

    /// <summary>0 drums, 1 vocals, 2 instrumental.</summary>
    public double[] StemLevel { get; } = [1, 1, 1];
    public bool HeadphoneCue { get; set; }

    /// <summary>The last load the app took; a tool clears it before it loads.</summary>
    public LoadAccepted? LastLoadAccepted { get; set; }

    /// <summary>The last load the app left alone because the deck already held the track; a tool clears it before it loads.</summary>
    public TrackAlreadyOnDeck? LastAlreadyOnDeck { get; set; }

    /// <summary>The last load that failed; a tool clears it before it loads.</summary>
    public TrackLoadFailed? LastLoadFailure { get; set; }

    /// <summary>0 low, 1 mid, 2 high: the last value sent through MCP (the app publishes none), null when none was.</summary>
    public double?[] EqSent { get; } = new double?[3];

    /// <summary>The last filter position sent through MCP (the app publishes none), null when none was.</summary>
    public double? FilterSent { get; set; }

    public bool IsLoaded => Content.IsLoaded && Content.LoadState == DeckLoadState.Loaded;
    public bool IsPlaying => Play.Phase != PlayPhase.Stopped;
    public string? FilePath => Content.Track?.FilePath;
    public double DurationSeconds => Content.Track?.Duration.TotalSeconds ?? 0;
}
