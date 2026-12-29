using Sholto.Data.Health;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.Audio.Native;

/// <summary>Takes the engine's events once a frame, on the app thread. Release events end buffer loans; that has to
/// happen often, as the engine holds at most 256 buffers, unpolled releases counted. Also hands a new sound thread to
/// the promoter.</summary>
internal sealed class NativeEventPump(
    NativeEngineSession session,
    IReadOnlyList<NativeDeckPlayback> decks,
    INativeThreadPromoter promoter,
    IEventPublisher events,
    ILog log) : IFrameTickHandler
{
    private const int BatchSize = 64;
    // More than the engine can have waiting; a bound so that one frame cannot spin here.
    private const int MostBatches = 128;

    private readonly NativeEngineSession _session = session;
    private readonly IReadOnlyList<NativeDeckPlayback> _decks = decks;
    private readonly INativeThreadPromoter _promoter = promoter;
    private readonly IEventPublisher _events = events;
    private readonly ILog _log = log;
    private readonly sh_event[] _batch = new sh_event[BatchSize];
    private readonly List<sh_event> _toTell = [];
    private long _promotedThread;

    public void OnFrame(DateTime now)
    {
        string faultText = "";
        long thread;
        lock (_session.Gate)
        {
            var engine = _session.Handle;
            if (engine == 0) return;
            for (int batch = 0; batch < MostBatches; batch++)
            {
                if (_session.Api.PollEvents(engine, _batch, out var count) != NativeMethods.SH_OK) break;
                for (int i = 0; i < count; i++)
                {
                    if (_batch[i].kind == NativeMethods.SH_EV_BUFFER_RELEASED) _session.Loans.End(_batch[i].a);
                    else _toTell.Add(_batch[i]);
                    if (_batch[i].kind == NativeMethods.SH_EV_FAULT) faultText = _session.Api.FaultText(engine);
                }
                if (count < _batch.Length) break;
            }
            thread = _session.Api.ReadEngine(engine).AudioThreadId;
        }

        if (thread != 0 && thread != _promotedThread)
        {
            _promotedThread = thread;
            _promoter.Promote((int)thread);
        }

        // Outside the gate: handlers call back into the decks.
        foreach (var e in _toTell) Tell(e, faultText);
        _toTell.Clear();
    }

    private void Tell(sh_event e, string faultText)
    {
        switch (e.kind)
        {
            case NativeMethods.SH_EV_END_OF_TRACK:
                foreach (var deck in _decks)
                    if (deck.Index == e.deck) deck.RaiseEndOfTrack();
                break;
            case NativeMethods.SH_EV_FAULT:
                _log.Error($"native engine fault: {faultText}");
                _events.Publish(new AudioEngineNotice("The sound engine stopped. Switch to another audio output, or restart Sholto."));
                break;
            case NativeMethods.SH_EV_ORDER_DROPPED:
                _log.Warn($"native engine dropped order {e.a} for deck {e.deck + 1}");
                break;
            case NativeMethods.SH_EV_DEVICE_LOST:
                _log.Warn("native engine: the sound card was lost");
                _session.DeviceLost = true;
                _events.Publish(new AudioEngineNotice("The sound card was disconnected. Choose another audio output, or restart Sholto."));
                break;
        }
    }
}
