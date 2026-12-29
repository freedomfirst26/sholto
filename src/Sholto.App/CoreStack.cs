using Sholto.App.Decks;
using Sholto.App.Decks.Loops;
using Sholto.App.Decks.MarkerGrid;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Glance;
using Sholto.App.Library;
using Sholto.App.Browsing;
using Sholto.App.Browsing.Rekordbox;
using Sholto.App.Loading;
using Sholto.App.Mixer;
using Sholto.App.Performance;
using Sholto.App.SetLists;

namespace Sholto.App;

/// <summary>The headless application core, built together over the two deck sessions.</summary>
public sealed class CoreStack(
    IDecks decks,
    IPlaybackRequests playback,
    IMixer mixer,
    ILibrarySession library,
    IDeckMemory memory,
    IDeckHotCues hotCues,
    IDeckCuePoint cuePoint,
    ITrackLoader loader,
    IBackspinFeel backspinFeel,
    ISearchPick searchPick,
    ITrackList trackList,
    ITrackListAnalysis trackListAnalysis,
    IManualLoopControl manualLoop,
    IDeckGridFollower gridFollower,
    ICrateMembershipCache crateMembership,
    IRekordboxImport? rekordboxImport,
    IDeckAutoGain autoGain,
    IMagnalockSwitch magnalock,
    SetListStack? setLists)
{
    public IDecks Decks { get; } = decks;
    public IPlaybackRequests Playback { get; } = playback;
    public IMixer Mixer { get; } = mixer;
    public ILibrarySession Library { get; } = library;
    /// <summary>The memory cues and saved loops of each deck's track (MEMORY, CUE/LOOP CALL, DELETE).</summary>
    public IDeckMemory Memory { get; } = memory;
    public IDeckHotCues HotCues { get; } = hotCues;
    public IDeckCuePoint CuePoint { get; } = cuePoint;
    public ITrackLoader Loader { get; } = loader;
    public IBackspinFeel BackspinFeel { get; } = backspinFeel;
    public ISearchPick SearchPick { get; } = searchPick;
    public ITrackList TrackList { get; } = trackList;
    public ITrackListAnalysis TrackListAnalysis { get; } = trackListAnalysis;

    /// <summary>Manual LOOP IN / LOOP OUT, RELOOP and the loop edge adjust.</summary>
    public IManualLoopControl ManualLoop { get; } = manualLoop;

    /// <summary>Moves every saved position of a track with the beatgrid when the DJ adjusts it.</summary>
    public IDeckGridFollower GridFollower { get; } = gridFollower;

    /// <summary>The crate membership snapshot Glance scopes with; whatever changes a crate invalidates it.</summary>
    public ICrateMembershipCache CrateMembership { get; } = crateMembership;

    /// <summary>Settings ▸ Import rekordbox library…; null while the import is switched off.</summary>
    public IRekordboxImport? RekordboxImport { get; } = rekordboxImport;

    /// <summary>Levels each deck by its track's measured loudness, under TRIM (Settings ▸ Auto gain).</summary>
    public IDeckAutoGain AutoGain { get; } = autoGain;

    /// <summary>Whether Magnalock may snap and hold by itself (the chain between the decks).</summary>
    public IMagnalockSwitch Magnalock { get; } = magnalock;

    /// <summary>Set lists: their store, queries, writes and song analysis; null while they are switched off.</summary>
    public SetListStack? SetLists { get; } = setLists;
}
