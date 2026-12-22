using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Library.Rekordbox;
using Sholto.App.Browsing.Rekordbox;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Messaging;
using Sholto.Data.RekordboxImport;
using Sholto.Data.Surface;
using Sholto.Data.Timing;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>The production <see cref="RekordboxImport"/> over a <see cref="LibrarySessionRig"/>'s library (songs
/// /music/a.mp3, b.mp3 and c.mp3), the real reader, matcher and factories, a recording import store, and deck
/// reloads written to <see cref="Reloads"/>. The app thread is immediate unless one is given.</summary>
internal sealed class RekordboxImportRig
{
    public static readonly Origin From = new(InterfaceIds.Bench, "test", "import");

    private readonly string _folder = Directory.CreateTempSubdirectory("sholto-rekordbox-").FullName;

    public RekordboxImportRig(int batchSize = 200, bool gatedStore = false, IAppThread? appThread = null)
    {
        Store = new RecordingImportStore(gatedStore);
        var options = Options.Create(new RekordboxImportOptions { BatchSize = batchSize });
        Import = new RekordboxImport(
            Library.Library, new DeckPair(Library.Deck1, Library.Deck2), new DeckTrackDataReload(
                new ReloadLogMemory(Reloads), new ReloadLogHotCues(Reloads), new ReloadLogCuePoint(Reloads), new ImmediateAppThread()),
            Membership, appThread ?? new ImmediateAppThread(), Library.Bus, new RekordboxCollectionFactory(),
            new RekordboxTrackMatcher(options),
            new TrackImportFactory(new RekordboxCueColours(), new ImportedGridFactory(options),
                Options.Create(new HotCueOptions()), Options.Create(new MemoryCueOptions())),
            new CrateImportFactory(), options, Logs.Create("Rekordbox"));
        Library.Bus.Subscribe(Events);
        Library.Bus.Subscribe(new ActionEventHandler<RekordboxImportChanged>(e =>
        {
            if (e.Phase is RekordboxImportPhase.Finished or RekordboxImportPhase.Failed) Ended.TrySetResult(e);
        }));
    }

    public LibrarySessionRig Library { get; } = new();
    public RecordingImportStore Store { get; }
    public List<string> Reloads { get; } = [];
    public CountingCrateMembershipCache Membership { get; } = new();
    public RecordingLogFactory Logs { get; } = new();
    public RekordboxImport Import { get; }
    public RecordingHandler<RekordboxImportChanged> Events { get; } = new();

    /// <summary>The first Finished or Failed.</summary>
    public TaskCompletionSource<RekordboxImportChanged> Ended { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Guid IdOf(Track track) => Library.Catalog.IdOf(track.FilePath);

    /// <summary>Scan the music folder (with the database stores), so the catalog holds the three songs with ids.</summary>
    public Task ScanAsync() => Library.Library.ScanAsync("/music", Library.Stack());

    /// <summary>Write <paramref name="xml"/> to a file and return its path.</summary>
    public string Write(string xml)
    {
        var path = Path.Combine(_folder, $"{Guid.NewGuid():N}.xml");
        File.WriteAllText(path, xml);
        return path;
    }

    public void Send(string path) => Import.Handle(new ImportRekordboxLibrary(path, From));

    /// <summary>Import <paramref name="xml"/> and wait for it to end.</summary>
    public async Task<RekordboxImportChanged> RunAsync(string xml)
    {
        Send(Write(xml));
        return await Ended.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }
}
