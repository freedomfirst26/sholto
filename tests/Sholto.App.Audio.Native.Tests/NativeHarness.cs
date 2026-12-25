using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Native;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>A session over the fake library with one deck, its pump and pooled audio to put on it.</summary>
internal sealed class NativeHarness
{
    public NativeHarness()
    {
        var log = Logs.Create("AudioEngine");
        Session = new NativeEngineSession(Api, new sh_engine_config { sample_rate = 48000 }, Loans, log);
        var decks = new NativeDeckPlaybackFactory(Session, new DeckEffectCatalog(), log);
        Deck = (NativeDeckPlayback)decks.Create(0);
        Pump = new NativeEventPump(Session, decks.Built, Promoter, Events, log);
        Session.Create();
        Deck.AnnounceEffects();
    }

    public FakeNativeEngineApi Api { get; } = new();
    public BufferLoans Loans { get; } = new();
    public RecordingLogFactory Logs { get; } = new();
    public RecordingPublisher Events { get; } = new();
    public RecordingPromoter Promoter { get; } = new();
    public TrackingBufferPool Pool { get; } = new();
    public NativeEngineSession Session { get; }
    public NativeDeckPlayback Deck { get; }
    public NativeEventPump Pump { get; }

    public AudioSamples Track(int samples = 96_000) => new(Pool.Rent(samples), 48000, 2);

    public StemSamples Stems(int samples = 96_000) =>
        new(Pool.Rent(samples), Pool.Rent(samples), Pool.Rent(samples), Pool.Rent(samples));

    public void Frame() => Pump.OnFrame(DateTime.UtcNow);

    /// <summary>The sound thread has applied every order for the deck.</summary>
    public void Apply(double position = 0, bool playing = false) =>
        Api.Decks[0] = new NativeDeckSnapshot(Api.LastSeq, position, playing);
}
