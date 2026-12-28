using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Native;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Rendering;

namespace Sholto.Interface.Bench.Engines;

/// <summary>Builds Rust engines of two decks. The library is looked at when the first one is asked for, so composing Bench
/// does not need it.</summary>
/// <param name="deckFactory">Builds each deck over the native playback.</param>
/// <param name="decoder">Decodes the files the decks load by path.</param>
/// <param name="logs">Where the engine's warnings go.</param>
public sealed class NativeBenchEngineFactory(IBenchDeckFactory deckFactory, IAudioFileDecoder decoder, ILogFactory logs)
    : IBenchEngineFactory
{
    // The app has two decks.
    private const int Decks = 2;

    private readonly IBenchDeckFactory _deckFactory = deckFactory;
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly ILogFactory _logs = logs;
    private readonly NativeBenchLibrary _library = new NativeBenchLibraryFactory().Create();
    private readonly List<NativeBenchEngine> _live = [];

    public IBenchEngine Create()
    {
        var log = _logs.Create("AudioEngine");
        var session = new NativeEngineSession(_library.Api, _library.Config(Decks), new BufferLoans(), log);
        var playbacks = new NativeDeckPlaybackFactory(session, new DeckEffectCatalog(), log);
        var pump = new NativeEventPump(session, playbacks.Built, new NoThreadPromoter(),
            new DataBus(new BenchHandlerFailureSink()), log);
        var output = new NativeBenchOutput(session, pump, new NativeTimingReader(_library));
        session.Create();
        var engine = new NativeBenchEngine(session, playbacks, output, _deckFactory, _decoder, e => _live.Remove(e));
        _live.Add(engine);
        return engine;
    }

    /// <summary>The outputs of the engines that hold any of <paramref name="decks"/>.</summary>
    internal IReadOnlyList<IBenchOutput> OutputsOf(IReadOnlyList<Deck> decks) =>
        [.. _live.Where(e => decks.Any(e.Owns)).Select(e => e.Output)];
}
