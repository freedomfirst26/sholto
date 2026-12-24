using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Library;
using Sholto.App.Browsing;
using Sholto.Data.Library;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.App.Decks;
using Sholto.TestSupport.Decks;
using Sholto.TestSupport.Diagnostics;
using Sholto.TestSupport.Logging;

namespace Sholto.TestSupport.Library;

/// <summary>A <see cref="LibrarySession"/> over two real deck sessions (scripted ports, no audio), a
/// scanner that finds <see cref="Tracks"/>, and fakes for every store a scan reads. The app thread is
/// immediate, so posted updates land at once.</summary>
internal sealed class LibrarySessionRig
{
    public static readonly Track Alpha = new("/music/a.mp3", "Alpha", "Zed", TimeSpan.FromMinutes(3));
    public static readonly Track Bravo = new("/music/b.mp3", "Bravo", "Abe", TimeSpan.FromMinutes(4));
    public static readonly Track Charlie = new("/music/c.mp3", "Charlie", "Abe", TimeSpan.FromMinutes(5));

    public LibrarySessionRig(params Track[] tracks) : this(new ImmediateAppThread(), null, tracks)
    {
    }

    public LibrarySessionRig(IAppThread appThread, params Track[] tracks) : this(appThread, null, tracks)
    {
    }

    /// <param name="deck1Provider">Replaces deck 1's analysis provider (the one a forced re-analysis uses), or null.</param>
    public LibrarySessionRig(IAppThread appThread, IAnalysisProvider? deck1Provider, params Track[] tracks)
        : this(appThread, new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create(), deck1Provider)).Session,
            new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create()), index: 1).Session, tracks)
    {
    }

    /// <summary>The library over the caller's own deck sessions.</summary>
    public LibrarySessionRig(IDeckSession deck1, IDeckSession deck2, params Track[] tracks)
        : this(new ImmediateAppThread(), deck1, deck2, tracks)
    {
    }

    /// <summary>The library over the caller's own deck sessions and app thread.</summary>
    public LibrarySessionRig(IAppThread appThread, IDeckSession deck1, IDeckSession deck2, Track[] tracks)
    {
        Tracks = tracks.Length > 0 ? tracks : [Alpha, Bravo, Charlie];
        Deck1 = deck1;
        Deck2 = deck2;
        Reporter = new AnalysisReporter(new[] { AnalysisSteps.Beats });
        Bus = new DataBus(new ThrowingFailureSink());
        Decks = new DeckPair(Deck1, Deck2);
        var catalog = new LibraryCatalog(Bus);
        LibraryCatalog = catalog;
        var seeds = new LibrarySeeds(catalog);
        var wiring = new LibraryDeckWiring(catalog, Decks, new Session(), Reporter, appThread, Logs.Create("DB"));
        Library = new LibrarySession(
            new FakeTrackScanner(Tracks),
            new NullKeyAnalysisStore(),
            new StemFilePresence(_ => Path.Combine(Path.GetTempPath(), "sholto-tests-no-stems"), new StemManifestFile()),
            Decks,
            catalog,
            wiring,
            seeds,
            appThread,
            Bus,
            Logs.Create("Library"),
            Logs.Create("Tags"));
    }

    public Track[] Tracks { get; }
    public IDeckSession Deck1 { get; }
    public IDeckSession Deck2 { get; }
    public DeckPair Decks { get; }
    public AnalysisReporter Reporter { get; }
    public DataBus Bus { get; }
    /// <summary>Every line the library session and its wiring wrote.</summary>
    public RecordingLogFactory Logs { get; } = new();
    public LibrarySession Library { get; }
    /// <summary>The catalog the library session holds its rows in.</summary>
    public LibraryCatalog LibraryCatalog { get; }

    public FakeTrackCatalog Catalog { get; } = new();
    public FakeCrateService Crates { get; } = new();
    public FakeTempoMultiplierStore Multipliers { get; } = new();

    /// <summary>The stores a scan reads and writes, over the given stored facts.</summary>
    public LibraryStack Stack(
        IReadOnlyDictionary<string, double>? bpms = null,
        FakeTagService? tags = null,
        FakeTempoMultiplierStore? multipliers = null) =>
        new(Catalog,
            tags ?? new FakeTagService(new Dictionary<Guid, IReadOnlyList<string>>()),
            new FakeBasicAnalysisStore(bpms ?? new Dictionary<string, double>()),
            multipliers ?? Multipliers);

    /// <summary>Scans <see cref="Tracks"/> over empty stores, so each track has a row and an id.</summary>
    public void Scan() => Library.ScanAsync("/music", Stack()).GetAwaiter().GetResult();

    /// <summary>The row for a track, as the session now holds it.</summary>
    public TrackSummary Row(Track track) => Library.Rows.Single(r => r.FilePath == track.FilePath);
}
