using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Browsing;
using Sholto.App.Decks;
using Sholto.App.Decks.MarkerGrid;
using Sholto.App.Library;
using Sholto.App.Tests.Library.Rekordbox;
using Sholto.App.Tests.Loading;
using Sholto.Data.Timing;

namespace Sholto.App.Tests.Decks.MarkerGrid;

/// <summary>A hot cue saved just before a grid edit, whose write has not reached the store yet when the grid moves.</summary>
public class SaveBeforeGridEditTests
{
    private static readonly Track Alpha = new("/music/a.mp3", "Alpha", "Zed", TimeSpan.FromMinutes(3));
    private static readonly Beatgrid Before = new(0, 0.5, 4, 180);
    private static readonly Beatgrid After = new(0.010, 0.5, 4, 180);

    private readonly F9SpyBeatgrid _grid = new();
    private readonly GatedHotCueStore _store = new();
    private readonly LibrarySessionRig _rig;
    private readonly DeckHotCues _hotCues;

    public SaveBeforeGridEditTests()
    {
        var ports = new ScriptedPorts(new TestDeckFactory().Create());
        ports.ScriptedPlayhead.PositionFrames = 16L * 48000;
        var deck1 = new DeckSessionRig(new F9BeatgridPorts(ports, _grid)).Session;
        _rig = new LibrarySessionRig(deck1, new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create())).Session, Alpha);
        _rig.Scan();
        var writes = new MarkerWriteQueue();
        var saves = new DeckTrackSaves(_rig.Decks, _rig.Library, new ImmediateAppThread(), writes, _rig.Logs.Create("HotCue"));
        _hotCues = new DeckHotCues(_rig.Decks, saves, _rig.Bus, Options.Create(new HotCueOptions()));
        _hotCues.Attach(_store);
        var follower = new DeckGridFollower(_rig.Decks, _rig.Library, new MarkerGridMapping(),
            new DeckTrackDataReload(new ReloadLogMemory([]), _hotCues, new ReloadLogCuePoint([]), new ImmediateAppThread()),
            writes, _rig.Logs.Create("MarkerGrid"));
        follower.Attach(new GatedHotCueGridStore(_store));
        deck1.BeginLoad(Alpha);
        deck1.LoadTrack(Alpha, Alpha.FilePath, [], bpmMultiplier: 1.0);
        ports.ScriptedPlayhead.PositionFrames = 16L * 48000;
    }

    private Guid Id => _rig.Library.TrackIdFor(Alpha.FilePath);

    [Fact]
    public void ACueStillBeingSavedMovesWithTheGrid()
    {
        _store.HoldWrites = true;
        _hotCues.Press(0, 0, pressed: true);

        _grid.RaiseGridAdjusted(Before, After);
        _store.ReleaseWrites();

        Assert.Equal(16.010, _store.Committed(Id, 0)!.Value.PositionSec, 9);
    }

    [Fact]
    public void ACueSavedAfterTheGridEditIsNotMovedTwice()
    {
        _store.HoldWrites = true;
        _hotCues.Press(0, 0, pressed: true);

        _grid.RaiseGridAdjusted(Before, After);
        _hotCues.SetAtPlayhead(0, 1);   // placed on the new grid while the move still waits
        _store.ReleaseWrites();

        Assert.Equal(16.010, _store.Committed(Id, 0)!.Value.PositionSec, 9);
        Assert.Equal(16.0, _store.Committed(Id, 1)!.Value.PositionSec, 9);
    }
}
