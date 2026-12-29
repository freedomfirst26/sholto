using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using NAudio.Wave;
using Sholto.App;
using Sholto.App.Analysis;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Harmony;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Processing;
using Sholto.App.Audio.Decoding;
using Sholto.App.Browsing;
using Sholto.App.Commands;
using Sholto.App.Decks;
using Sholto.App.Decks.Loops;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Dsp;
using Sholto.App.Glance;
using Sholto.App.Library;
using Sholto.App.Lifecycle;
using Sholto.App.Loading;
using Sholto.App.Mixer;
using Sholto.App.Performance;
using Sholto.App.Recording;
using Sholto.App.SetLists;
using Sholto.App.Storage;
using Sholto.App.Storage.Backup;
using Sholto.App.Storage.Database;
using Sholto.App.Transitions;
using Sholto.App.VocalClash;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp.Tests.EndToEnd;
using Sholto.TestSupport.Decks;
using Sholto.TestSupport.Tools;

namespace Sholto.Host.Tests.SetLists;

/// <summary>A music folder and a library database file of the test's own, and the app over them as the host builds it with
/// Features.SetLists on: the real core, command handlers, scanner and stores, behind the real MCP socket. Left out are the
/// screen, the controller, the sound card and the beat tracker (a song's analysis is made from its
/// <see cref="FixtureSong"/>).</summary>
internal sealed class SetListLibraryFixture : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("sholto-sets-");
    private readonly IReadOnlyList<FixtureSong> _songs;
    private readonly IPhraseSectionAnalyzer _sections;
    private readonly BarFeatureExtractor _bars = new(new PhraseSectionOptions());
    private readonly SongAnalysisFactory _analyses = new();
    private readonly RecordingLogFactory _logs = new();
    private readonly KeyFactory _keys = new();
    private readonly TaskCompletionSource _analysisMayFinish = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private PumpedAdapter? _app;

    /// <param name="fixedSections">True: every song has exactly the sections it was given. False: the app's own analyser finds them.</param>
    public SetListLibraryFixture(IReadOnlyList<FixtureSong> songs, bool fixedSections)
    {
        _songs = songs;
        var options = new PhraseSectionOptions();
        _sections = fixedSections ? new FixedSongSections(songs) : new PhraseSectionAnalyzer(_bars, new PhraseSectionLabeler(options), options);
        Directory.CreateDirectory(MusicFolder);
        foreach (var song in songs) WriteAudio(PathOf(song));
    }

    /// <summary>Every handler of the running app that threw.</summary>
    public IReadOnlyList<HandlerFailure> Failures => _app?.Failures ?? [];

    private string MusicFolder => Path.Combine(_folder.FullName, "music");

    private string DatabasePath => Path.Combine(_folder.FullName, "library.db");

    /// <summary>Puts the songs in a new database, with what has been analysed about each.</summary>
    public async Task SeedAsync()
    {
        var database = await OpenDatabaseAsync();
        await database.Tracks.UpsertAsync(await Scanner().ScanAsync(MusicFolder));
        await GiveIdsAsync();
        foreach (var song in _songs.Where(song => song.Analysed))
        {
            await database.BasicAnalyses.PutAsync(PathOf(song), _analyses.Create(song));
            Assert.True(_keys.TryFromCamelot(song.Camelot, out var key));
            await database.KeyAnalyses.PutAsync(PathOf(song), new KeyAnalysis(key));
            if (song.Vocals) await database.VocalDetections.PutAsync(PathOf(song), []);
        }
    }

    /// <summary>Starts the app over the database file and scans the music folder.</summary>
    public async Task<SocketConversation> StartAsync()
    {
        var database = await OpenDatabaseAsync();
        CoreStack? core = null;
        _app = new PumpedAdapter(setLists: true, (bus, appThread, clock) => core = BuildApp(database, bus, appThread, clock));
        await core!.Library.ScanAsync(MusicFolder,
            new LibraryStack(database.Tracks, database.Tags, database.BasicAnalyses, database.TempoMultipliers));
        return new SocketConversation(_app.SocketPath);
    }

    /// <summary>Closes the app and every connection to its database.</summary>
    public void Stop()
    {
        _app?.Dispose();
        _app = null;
        SqliteConnection.ClearAllPools();
    }

    /// <summary>Until this is called, a song being analysed stays that way.</summary>
    public void LetAnalysisFinish() => _analysisMayFinish.TrySetResult();

    public void Dispose()
    {
        LetAnalysisFinish();
        Stop();
        _folder.Delete(recursive: true);
    }

    private string PathOf(FixtureSong song) => Path.Combine(MusicFolder, song.Title + ".wav");

    private TrackScanner Scanner() => new(new FileRatingScale());

    private Task<DatabaseStack> OpenDatabaseAsync() =>
        new SholtoStorage(new DatabaseStackFactory(_keys, _logs), new SholtoDbContextOptionsFactory(), new LibraryBackup(),
            new FixtureLocation(DatabasePath), _logs).OpenAsync();

    // The catalogue makes up its own ids; the worked example names its songs by fixed ones.
    private async Task GiveIdsAsync()
    {
        await using var connection = new SqliteConnection($"Data Source={DatabasePath}");
        await connection.OpenAsync();
        foreach (var song in _songs)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE Tracks SET Id = $id WHERE Path = $path";
            command.Parameters.AddWithValue("$id", song.TrackId.ToString());
            command.Parameters.AddWithValue("$path", PathOf(song));
            Assert.Equal(1, await command.ExecuteNonQueryAsync());
        }
    }

    // A second of silence. The scanner reads its header, and the title from its name; analysing it decodes it.
    private void WriteAudio(string path)
    {
        using var writer = new WaveFileWriter(path, new WaveFormat(48000, 16, 2));
        writer.Write(new byte[48000 * 4], 0, 48000 * 4);
    }

    private CoreStack BuildApp(DatabaseStack database, DataBus bus, IAppThread appThread, IFrameClock clock)
    {
        var analysis = new DbAnalysisProvider(new AnalysisProvider(AnalyseAsync), database.BasicAnalyses, _logs);
        var keyAnalyzer = new KeyAnalyzer(Options.Create(new KeyAnalysisOptions()));
        var core = new CoreFactory(
            Scanner(), database.KeyAnalyses, new StemFilePresence(_ => Path.Combine(_folder.FullName, "no-stems"), new StemManifestFile()),
            new AnalysisReporter([AnalysisSteps.Beats]), keyAnalyzer, new AudioFileDecoder([new WavDecodeStrategy(new NAudioDecoding())]),
            new EqualPowerCrossfade(), appThread, bus, clock, new UnavailableStemSeparator(), Options.Create(new LoadOptions()),
            Options.Create(new HotCueOptions()), _logs, Options.Create(new ManualLoopOptions()), Options.Create(new MemoryCueOptions()),
            rekordboxImportOptions: null, Options.Create(new AutoGainOptions()), Options.Create(new MagnetismOptions()), new BufferPool<float>(Options.Create(new BufferPoolOptions())),
            Options.Create(new SetListOptions()), Options.Create(new TransitionOptions()), new SectionLayoutFactory(_sections, _logs.Create("SongProfiles")), _bars, TimeProvider.System)
            .Build(CreateDeck(0), CreateDeck(1));

        // What the lifecycle hands over once the database is open. The scan, which comes later here, files the songs into the
        // All Tracks crate in the background, and that would still be writing when the folder is deleted; so no crates yet.
        core.SetLists!.Stores.Attach(new SetListStores(database.SetLists, database.VocalDetections, database.VocalRegionEdits,
            database.GridAdjustments, database.BasicAnalyses));

        var performance = new PerformanceFactory(_logs, bus).Build(core.Decks, core.Playback, Options.Create(new ScratchOptions()),
            Options.Create(new MagnetismOptions()), Options.Create(new VocalClashOptions()), Options.Create(new TransitionOptions()), clock,
            core.ManualLoop, core.Memory, core.Magnalock);
        new CommandHandlersFactory(appThread, bus, new NullHintCounter(), Options.Create(new GlanceOptions()), _logs,
            Options.Create(new BeatJumpOptions()), new NullMixRecording()).Register(
            bus, bus, core, new CueRouting(core.Decks, new MasterCueOutput(new EqualPowerCrossfade()), bus), new InspectMode(bus),
            performance.Platter, new NullAppLifecycle(), transition: null, setPlayer: null);
        return core;

        IDeckSession CreateDeck(int deck) => new DeckSessionFactory(
            new FixedDeckFactory(new ScriptedPorts(new TestDeckFactory().Create(), analysis)), _sections, clock, appThread, bus, _logs,
            new NullAudioCallbackStamp()).Create(deck);
    }

    private async Task<BasicAnalysis> AnalyseAsync(DecodedTrack track, CancellationToken ct)
    {
        await _analysisMayFinish.Task.WaitAsync(ct);
        return _analyses.Create(_songs.Single(song => PathOf(song) == track.FilePath));
    }
}
