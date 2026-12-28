using Sholto.App.Audio.Playback;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.TestSupport.Decks;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests.Pooling;

public sealed class PooledDeckLoadTests : IDisposable
{
    private const int Rate = 48000;
    private readonly MiniAudioEngine _engine = new();
    private readonly RecordingPlaybackProviderFactory _providers = new();
    private readonly BufferPool<float> _pool = new(Options.Create(new BufferPoolOptions()));
    private readonly Deck _deck;

    public PooledDeckLoadTests()
    {
        _deck = (Deck)new TestDeckFactory(_providers).Create().Tempo;
        _deck.AttachEngine(_engine, new AudioFormat { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 });
    }

    public void Dispose() => _engine.Dispose();

    private StemSamples PooledStems(int length) =>
        new(_pool.Rent(length), _pool.Rent(length), _pool.Rent(length), _pool.Rent(length));

    [Fact]
    public void A_pooled_track_plays_only_its_own_length()
    {
        var track = _pool.Rent(Rate * 2);
        _pool.Rent(Rate * 4).Release(); // a bigger array exists, so the next rent of the track's size is not exact
        var longer = _pool.Rent(Rate * 2);
        Assert.True(longer.Capacity > longer.Length);

        _deck.Load("pooled.wav", new AudioSamples(longer, Rate, 2));

        Assert.Equal(Rate * 2, _providers.LastScratch!.Length);
        track.Release();
    }

    [Fact]
    public void Unloading_hands_the_track_and_its_stems_back_to_the_pool()
    {
        _deck.Load("pooled.wav", new AudioSamples(_pool.Rent(Rate * 2), Rate, 2));
        var stems = PooledStems(Rate * 2);
        _deck.Loading.SwitchToStemMode(_deck.Loading.BuildStemProvider(stems), stems);

        _deck.Unload();

        // The analysis run holds its own reference to the track until it ends; the stems come back at once.
        Assert.True(SpinWait.SpinUntil(() => _pool.IdleCount == 5, 5000), $"idle {_pool.IdleCount}");
    }

    [Fact]
    public void A_paused_deck_switches_to_stems_at_once()
    {
        _deck.Load("pooled.wav", new AudioSamples(_pool.Rent(Rate * 2), Rate, 2));
        var stems = PooledStems(Rate * 2);
        var provider = _deck.Loading.BuildStemProvider(stems);

        _deck.Loading.SwitchToStemMode(provider, stems);

        Assert.Same(provider, ((SoundFlowDeckPlayback)_deck.Playback).StemProvider);
        Assert.True(_deck.StemsLoaded);
    }
}
