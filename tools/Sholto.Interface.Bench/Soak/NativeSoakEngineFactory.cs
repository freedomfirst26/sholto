using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Playback;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.Headless;

namespace Sholto.Interface.Bench.Soak;

/// <summary>Builds the Rust engine for one soak run. No playback device is opened.</summary>
internal sealed class NativeSoakEngineFactory(NativeBenchLibrary library, ILogFactory logs)
{
    private readonly NativeBenchLibrary _library = library;
    private readonly ILogFactory _logs = logs;

    public ISoakEngine Create(SoakShape shape)
    {
        var log = new SoakOrderLog(_logs.Create("AudioEngine"));
        var session = new NativeEngineSession(_library.Api, _library.Config(shape.Decks), new BufferLoans(), log);
        var playbacks = new NativeDeckPlaybackFactory(session, new DeckEffectCatalog(), log);
        var decks = new IDeckPlayback[shape.Decks];
        for (int i = 0; i < decks.Length; i++) decks[i] = playbacks.Create(i);
        session.Create();
        // Until a deck's effect chain is announced it drops every effect setting.
        foreach (var deck in playbacks.Built) deck.AnnounceEffects();
        var pump = new NativeEventPump(session, playbacks.Built, new NoThreadPromoter(),
            new DataBus(new BenchHandlerFailureSink()), log);
        return new NativeSoakEngine(session, decks, pump,
            new NativeTestLoopThread(session, shape.Channels, shape.FramesPerBlock), new NativeTimingReader(_library), log);
    }
}
