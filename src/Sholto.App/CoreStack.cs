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

namespace Sholto.App;

/// <summary>The headless application core, built together over the two deck sessions: the decks, the
/// play/brake requests, the mixer, the library, the deck memory cues and saved loops, deck hot cues, the deck cue points, the track loader and the backspin release setting, the search pick, the Track List, the Track List analysis, the manual loop, the active saved loop and the grid follower that moves saved positions with the beatgrid, the crate membership cache, the rekordbox import and auto gain. No Avalonia types,
/// no dispatcher: interfaces and the composition root take what they need from it.</summary>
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
    TrackListAnalysisHandler trackListAnalysis,
    IManualLoopControl manualLoop,
    IActiveLoopArming activeLoop,
    IDeckGridFollower gridFollower,
    ICrateMembershipCache crateMembership,
    IRekordboxImport rekordboxImport,
    IDeckAutoGain autoGain)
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
    public TrackListAnalysisHandler TrackListAnalysis { get; } = trackListAnalysis;

    /// <summary>Manual LOOP IN / LOOP OUT, RELOOP and the loop edge adjust.</summary>
    public IManualLoopControl ManualLoop { get; } = manualLoop;

    /// <summary>Engages a track's active saved loop when playback reaches it.</summary>
    public IActiveLoopArming ActiveLoop { get; } = activeLoop;

    /// <summary>Moves every saved position of a track with the beatgrid when the DJ adjusts it.</summary>
    public IDeckGridFollower GridFollower { get; } = gridFollower;

    /// <summary>The crate membership snapshot Glance scopes with; whatever changes a crate invalidates it.</summary>
    public ICrateMembershipCache CrateMembership { get; } = crateMembership;

    /// <summary>Settings ▸ Import rekordbox library…</summary>
    public IRekordboxImport RekordboxImport { get; } = rekordboxImport;

    /// <summary>Levels each deck by its track's measured loudness, under TRIM (Settings ▸ Auto gain).</summary>
    public IDeckAutoGain AutoGain { get; } = autoGain;
}
