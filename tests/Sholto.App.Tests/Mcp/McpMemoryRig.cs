using System.Text.Json;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Harmony;
using Sholto.App.Audio.Decoding;
using Sholto.App.Browsing;
using Sholto.App.Decks;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Library;
using Sholto.App.Storage;
using Sholto.App.Storage.Backup;
using Sholto.App.Storage.Database;
using Sholto.App.Tests.Decks;
using Sholto.App.Tests.Library;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Cues;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp;
using Sholto.Interface.Mcp.CueTools;
using Sholto.Interface.Mcp.Dispatch;
using Sholto.Interface.Mcp.Replies;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.App.Tests.Mcp;

/// <summary>The MCP cue tools over the real thing: the real command handlers and <see cref="DeckMemory"/>, a real library
/// database in a temporary folder, a real bus and one real app thread. Only the audio is scripted. Alpha is on deck 1.</summary>
internal sealed class McpMemoryRig : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "sholto-tests", Guid.NewGuid().ToString("N"));
    private readonly SingleThreadAppThread _appThread = new();
    private readonly ManualFrameClock _clock = new();
    private readonly MarkerWriteQueue _writes = new();
    private readonly ScriptedPorts _ports = new(new TestDeckFactory().Create());
    private readonly LibrarySessionRig _library;
    private readonly AppSnapshot _snapshot;
    private readonly ToolRunner _runner;
    private DatabaseStack? _database;

    public McpMemoryRig()
    {
        Track = LibrarySessionRig.Alpha with { FilePath = Path.Combine(_folder, "a.mp3") };
        Directory.CreateDirectory(_folder);
        File.WriteAllBytes(Track.FilePath, []);
        var deck1 = new DeckSessionRig(new SeekRecordingPorts(_ports, new SeekRecordingTransport(_ports))).Session;
        var deck2 = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create()), index: 1).Session;
        _library = new LibrarySessionRig(_appThread, deck1, deck2, [Track]);
        var log = _library.Logs.Create("Memory");
        Memory = new DeckMemory(_library.Decks, new DeckTrackSaves(_library.Decks, _library.Library, _appThread, _writes, log), _appThread,
            _library.Bus, new BeatSnap(), new SavedLoopBeats(), Options.Create(new MemoryCueOptions()), log);
        var handlers = new MemoryCommandHandlers(_library.Decks, Memory);
        _library.Bus.Register<AddMarker>(handlers);
        _library.Bus.Register<CallMemoryPoint>(handlers);
        _library.Bus.Register<UpdateMemoryPoint>(handlers);
        _library.Bus.Register<DeleteMemoryPoint>(handlers);
        new DeckEventPublisher(deck1, _library.Bus).Start();
        new DeckEventPublisher(deck2, _library.Bus).Start();

        // A slow machine may take its time over the first save: the test is about what is saved, not how fast.
        var options = Options.Create(new McpOptions { CueSaveWaitSeconds = 30 });
        _snapshot = new AppSnapshot(_library.Bus, phraseTransitions: false);
        var replies = new ToolReplies(_snapshot);
        _runner = new ToolRunner(new ToolCatalog(new CueToolsFactory(_library.Bus, _snapshot, replies, options).Create()),
            _appThread, _clock, replies, options, TimeProvider.System, _library.Logs.Create("Mcp"));
    }

    private DeckMemory Memory { get; }

    /// <summary>Its file is on disk (empty): the library database takes no track whose file is gone.</summary>
    private Track Track { get; }

    /// <summary>Opens the database, scans the track into it and loads that on deck 1, playhead at 32 s.</summary>
    public async Task StartAsync()
    {
        _database = await new SholtoStorage(new DatabaseStackFactory(new KeyFactory(), _library.Logs), new SholtoDbContextOptionsFactory(),
            new LibraryBackup(), new LibraryLocation(), _library.Logs).OpenAsync(Path.Combine(_folder, "library.db"));
        await _library.Library.ScanAsync(_folder,
            new LibraryStack(_database.Tracks, _database.Tags, _database.BasicAnalyses, _database.TempoMultipliers));
        await RunAsync(() =>
        {
            _snapshot.Start();
            _runner.Start();
            Memory.Attach(_database.MemoryPoints);
            _library.Deck1.BeginLoad(Track);
            _library.Deck1.LoadTrack(Track, Track.FilePath, [], bpmMultiplier: 1.0);
            _ports.ScriptedPlayhead.PositionFrames = 32L * AudioFileDecoder.TargetSampleRate;
        });
        // The deck takes cues only once it has read the track's saved ones.
        await Memory.ReloadAsync(0);
    }

    /// <summary>Calls a tool as Claude does and hands back its answer.</summary>
    public async Task<JsonElement> CallAsync(string tool, string arguments)
    {
        using var json = JsonDocument.Parse(arguments);
        var answer = _runner.RunAsync(tool, json.RootElement, TestContext.Current.CancellationToken);
        while (!answer.IsCompleted) await RunAsync(_clock.Tick);
        var result = await answer;
        Assert.False(result.IsError, result.Json);
        return JsonElement.Parse(result.Json);
    }

    /// <summary>What the database holds for the track, once every write made so far is in.</summary>
    public async Task<IReadOnlyList<MemoryPoint>> StoredAsync()
    {
        await SettleAsync();
        return await _database!.MemoryPoints.ListAsync(_library.Library.TrackIdFor(Track.FilePath));
    }

    public void Dispose()
    {
        RunAsync(() =>
        {
            _runner.Dispose();
            _snapshot.Dispose();
        }).GetAwaiter().GetResult();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    private async Task SettleAsync()
    {
        await _writes.Pending;
        await RunAsync(() => { });
    }

    private Task RunAsync(Action action) => _appThread.InvokeAsync(action);
}
