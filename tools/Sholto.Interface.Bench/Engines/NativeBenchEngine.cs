using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Playback;
using Sholto.Interface.Bench.Rendering;

namespace Sholto.Interface.Bench.Engines;

/// <summary>One Rust engine, rendered offline: the app's native decks (through their
/// <see cref="IDeckPlaybackFactory"/>), its session and its event pump.</summary>
internal sealed class NativeBenchEngine(
    NativeEngineSession session,
    IDeckPlaybackFactory playbacks,
    NativeBenchOutput output,
    IBenchDeckFactory deckFactory,
    Action<NativeBenchEngine> disposed) : IBenchEngine
{
    private readonly NativeEngineSession _session = session;
    private readonly IDeckPlaybackFactory _playbacks = playbacks;
    private readonly NativeBenchOutput _output = output;
    private readonly IBenchDeckFactory _deckFactory = deckFactory;
    private readonly Action<NativeBenchEngine> _disposed = disposed;
    private readonly List<Deck> _decks = [];

    public Deck CreateDeck()
    {
        var native = (NativeDeckPlayback)_playbacks.Create(_decks.Count);
        var deck = _deckFactory.CreateDeck(native);
        _decks.Add(deck);
        return deck;
    }

    public void Attach(Deck deck) => ((NativeDeckPlayback)deck.Playback).AnnounceEffects();

    public bool Owns(Deck deck) => _decks.Contains(deck);

    public IBenchOutput Output => _output;

    public void Dispose()
    {
        _session.Destroy();
        _disposed(this);
    }
}
