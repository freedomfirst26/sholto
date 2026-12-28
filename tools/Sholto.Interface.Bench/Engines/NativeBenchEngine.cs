using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Playback;
using Sholto.Interface.Bench.Rendering;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Engines;

/// <summary>One Rust engine, rendered offline: the app's native decks (through their
/// <see cref="IDeckPlaybackFactory"/>), its session and its event pump.</summary>
internal sealed class NativeBenchEngine(
    NativeEngineSession session,
    IDeckPlaybackFactory playbacks,
    NativeBenchOutput output,
    IBenchDeckFactory deckFactory,
    IAudioFileDecoder decoder,
    Action<NativeBenchEngine> disposed) : IBenchEngine
{
    private readonly NativeEngineSession _session = session;
    private readonly IDeckPlaybackFactory _playbacks = playbacks;
    private readonly NativeBenchOutput _output = output;
    private readonly IBenchDeckFactory _deckFactory = deckFactory;
    private readonly IAudioFileDecoder _decoder = decoder;
    private readonly Action<NativeBenchEngine> _disposed = disposed;
    private readonly List<Deck> _decks = [];

    public Deck CreateDeck()
    {
        var native = (NativeDeckPlayback)_playbacks.Create(_decks.Count);
        var deck = _deckFactory.CreateDeck(new NativeBenchDeckPlayback(native, _decoder));
        _decks.Add(deck);
        return deck;
    }

    public void Attach(Deck deck) => ((NativeBenchDeckPlayback)deck.Playback).Inner.AnnounceEffects();

    public bool Owns(Deck deck) => _decks.Contains(deck);

    public IBenchOutput CreateOutput(AudioFormat deviceFormat, IReadOnlyList<Deck> decks, ICueOutputRouterFactory routers) => _output;

    public IBenchOutput Output => _output;

    public void Dispose()
    {
        _session.Destroy();
        _disposed(this);
    }
}
