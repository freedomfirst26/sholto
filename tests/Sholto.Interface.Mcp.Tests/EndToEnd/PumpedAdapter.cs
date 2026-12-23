using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp.Tests.Doubles;

namespace Sholto.Interface.Mcp.Tests.EndToEnd;

/// <summary>The whole adapter over a real bus, app thread and socket. The app behind the bus has deck 2 loaded and handles
/// only <see cref="TogglePlay"/>.</summary>
public sealed class PumpedAdapter : IDisposable
{
    // Short: a Unix socket path holds at most 108 bytes.
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "smcp-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly DataBus _bus;
    private readonly PumpedAppThread _appThread;
    private readonly IMcpAdapter _adapter;
    private bool _stopped;

    public PumpedAdapter()
    {
        SocketPath = Path.Combine(_folder, "m.sock");
        _bus = new DataBus(new RecordingFailureSink());
        Play = new TogglePlayDouble(_bus);
        _bus.Register(Play);
        Load(1);

        var clock = new ManualFrameClock();
        _appThread = new PumpedAppThread(clock);
        _adapter = new McpAdapterFactory(_bus, _bus, _bus, _appThread, clock,
            Options.Create(new McpOptions { SocketPath = SocketPath }), new RecordingLogFactory(), TimeProvider.System,
            phraseTransitions: false, setLists: false).Create();
        _appThread.Run(_adapter.Start);
    }

    public string SocketPath { get; }

    public TogglePlayDouble Play { get; }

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
