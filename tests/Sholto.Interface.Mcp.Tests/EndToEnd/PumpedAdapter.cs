using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp.Tests.Doubles;

namespace Sholto.Interface.Mcp.Tests.EndToEnd;

/// <summary>The whole adapter over a real bus, app thread and socket. Unless a test brings its own app, the one behind the bus
/// has deck 2 loaded and handles only <see cref="TogglePlay"/>.</summary>
public sealed class PumpedAdapter : IDisposable
{
    // Short: a Unix socket path holds at most 108 bytes.
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "smcp-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly RecordingFailureSink _failures = new();
    private readonly DataBus _bus;
    private readonly PumpedAppThread _appThread;
    private readonly IMcpAdapter _adapter;
    private bool _stopped;

    public PumpedAdapter() : this(setLists: false, app: null)
    {
    }

    /// <param name="setLists">Features.SetLists: true adds the song and set list tools.</param>
    /// <param name="screenshots">SHOLTO_ASSISTANT_SCREENSHOTS=1: true adds the screenshot tool.</param>
    /// <param name="app">Builds the app behind the bus, on the app thread, before the adapter starts; null for the small one.</param>
    public PumpedAdapter(bool setLists, Action<DataBus, IAppThread, IFrameClock>? app, bool screenshots = false)
    {
        SocketPath = Path.Combine(_folder, "m.sock");
        _bus = new DataBus(_failures);
        Play = new TogglePlayDouble(_bus);
        var clock = new ManualFrameClock();
        _appThread = new PumpedAppThread(clock);
        _appThread.Run(() =>
        {
            if (app is not null)
            {
                app(_bus, _appThread, clock);
                return;
            }
            _bus.Register(Play);
            Load(1);
        });
        _adapter = new McpAdapterFactory(_bus, _bus, _bus, _appThread, clock,
            Options.Create(new McpOptions { SocketPath = SocketPath }), new RecordingLogFactory(), TimeProvider.System,
            phraseTransitions: false, setLists: setLists, screenshots: screenshots).Create();
        _appThread.Run(() => _adapter.Start());
    }

    public string SocketPath { get; }

    public TogglePlayDouble Play { get; }

    /// <summary>Every handler that threw on the bus.</summary>
    public IReadOnlyList<HandlerFailure> Failures => _failures.Failures;

    public void LoadDeck1() => _appThread.Run(() => Load(0));

    /// <summary>Closes the adapter, as the app does on its way out.</summary>
    public void Stop()
    {
        if (_stopped) return;
        _stopped = true;
        _appThread.Run(_adapter.Dispose);
    }

    public void Dispose()
    {
        Stop();
        _appThread.Dispose();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    private void Load(int deck) => _bus.Publish(new DeckContentChanged(
        deck, new DeckTrack($"/m/{deck + 1}.flac", $"Track {deck + 1}", "Artist", TimeSpan.FromMinutes(5)), DeckLoadState.Loaded, true, null));
}
