using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio;
using Sholto.App.Decks;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Library;
using Sholto.App.Browsing;
using Sholto.App.Library.Markers;
using Sholto.App.Tests.Segments;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>Two real deck sessions whose transport records its seeks (and moves the scripted playhead) and whose loop
/// engine is scripted, a library that has scanned the two rig tracks, a <see cref="DeckMemory"/> over a store and an
/// <see cref="ActiveLoopArming"/> on a manual frame clock. Deck 1 loads with a 120 BPM grid (a beat every 0.5 s).</summary>
internal sealed class MemoryRig
{
    public static readonly Track Alpha = new("/music/a.mp3", "Alpha", "Zed", TimeSpan.FromMinutes(3));
    public static readonly Track Bravo = new("/music/b.mp3", "Bravo", "Abe", TimeSpan.FromMinutes(4));

    private readonly ScriptedPorts _ports1;

    public MemoryRig(IMemoryPointStore? store = null, MemoryCueOptions? options = null)
    {
        _ports1 = new ScriptedPorts(new TestDeckFactory().Create());
        var ports2 = new ScriptedPorts(new TestDeckFactory().Create());
        Transport = new SeekRecordingTransport(_ports1);
        Deck1 = new DeckSessionRig(new LoopSeekPorts(_ports1, Transport, Looping)).Session;
        Deck2 = new DeckSessionRig(new LoopSeekPorts(ports2, new SeekRecordingTransport(ports2), new RecordingLooping())).Session;
        var decks = new DeckPair(Deck1, Deck2);
        var catalog = new LibraryCatalog(Bus);
        var wiring = new LibraryDeckWiring(
            catalog, decks, new Session(), new AnalysisReporter(new[] { AnalysisSteps.Beats }), new ImmediateAppThread(), Logs.Create("DB"));
        Library = new LibrarySession(
            new FakeTrackScanner([Alpha, Bravo]), new NullKeyAnalysisStore(),
            new StemFilePresence(_ => Path.Combine(Path.GetTempPath(), "sholto-tests-no-stems")),
            decks, catalog, wiring, new LibrarySeeds(catalog), new ImmediateAppThread(), Bus, Logs.Create("Library"), Logs.Create("Tags"));
        Library.ScanAsync("/music", new LibraryStack(
            new FakeTrackCatalog(), new FakeTagService(new Dictionary<Guid, IReadOnlyList<string>>()),
            new FakeBasicAnalysisStore(new Dictionary<string, double>()), new FakeTempoMultiplierStore())).GetAwaiter().GetResult();
        Store = store ?? new FakeMemoryPointStore();
        Bus.Subscribe(Published);
        Bus.Subscribe(Added);
        Memory = new DeckMemory(decks, Library, new ImmediateAppThread(), Bus, new BeatSnap(), new SavedLoopBeats(),
            Options.Create(options ?? new MemoryCueOptions()), Logs.Create("Memory"));
        Arming = new ActiveLoopArming(decks, Memory, new SavedLoopBeats(), Clock);
        Memory.Attach(Store);
    }

    public IDeckSession Deck1 { get; }
    public IDeckSession Deck2 { get; }
    public RecordingLooping Looping { get; } = new();
    public SeekRecordingTransport Transport { get; }
    public DataBus Bus { get; } = new(new ThrowingFailureSink());
    public RecordingLogFactory Logs { get; } = new();
    public LibrarySession Library { get; }
    public IMemoryPointStore Store { get; }
    public RecordingHandler<DeckMemoryChanged> Published { get; } = new();
    public RecordingHandler<MarkerAdded> Added { get; } = new();
    public DeckMemory Memory { get; }
    public ActiveLoopArming Arming { get; }
    public ManualFrameClock Clock { get; } = new(new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc));

    /// <summary>The points last published for deck 1.</summary>
    public MemoryPoint[] Latest => Published.Received.Last(e => e.Deck == 0).Points;

    public Guid IdOf(Track track) => Library.TrackIdFor(track.FilePath);

    /// <summary>Loads <paramref name="track"/> on deck 1 with a 120 BPM grid and parks the playhead.</summary>
    public void Load(Track track, double playheadSec = 0)
    {
        Deck1.BeginLoad(track);
        Deck1.LoadTrack(track, track.FilePath, [], bpmMultiplier: 1.0);
        _ports1.Loading.Analysis.Set(new SyntheticTrackBuilder(120).AddStandardStructure().Build().Analysis);
        Park(playheadSec);
    }

    public void Park(double sec) => _ports1.ScriptedPlayhead.PositionFrames = (long)Math.Round(sec * AudioFileDecoder.TargetSampleRate);

    public void SetPlaying(bool playing)
    {
        _ports1.ScriptedLoading.IsPlaying = playing;
        Deck1.SyncPlayPosition();
    }

    /// <summary>Scripts a running loop on deck 1 and forgets the engage call.</summary>
    public void RunLoop(double startSec, double endSec)
    {
        Looping.EngageLoop(startSec, endSec, null);
        Looping.Engages.Clear();
        Looping.Calls.Clear();
    }

    /// <summary>Seeds the store with a point for <paramref name="track"/> (before it loads).</summary>
    public MemoryPoint Seed(Track track, double startSec, double? endSec = null, bool active = false)
    {
        var point = Store.AddAsync(IdOf(track), startSec, endSec, endSec is null ? CueColour.Red : CueColour.Orange).GetAwaiter().GetResult();
        if (!active) return point;
        var activated = point with { IsActiveLoop = true };
        Store.UpdateAsync(IdOf(track), activated).GetAwaiter().GetResult();
        return activated;
    }

    public IReadOnlyList<MemoryPoint> Stored(Track track) => Store.ListAsync(IdOf(track)).GetAwaiter().GetResult();
}
