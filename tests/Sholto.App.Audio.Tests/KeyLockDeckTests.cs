using Sholto.App.Audio.Playback;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Scratching;
using Sholto.TestSupport.Decks;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests;

/// <summary>The deck arbitrates Key lock against scratching the way it arbitrates speed: it starts key-locked, a
/// scratch plays as vinyl and hands Key lock back on release, and stems landing mid-play keep both the speed and
/// Key lock. A real <see cref="Deck"/> from <see cref="TestDeckFactory"/>, attached to an engine with no device
/// started, loaded from memory.</summary>
public sealed class KeyLockDeckTests : IDisposable
{
    private const int Rate = 48000;
    private readonly MiniAudioEngine _engine = new();
    private readonly RecordingPlaybackProviderFactory _providers = new();
    private readonly Deck _deck;

    public KeyLockDeckTests()
    {
        _deck = (Deck)new TestDeckFactory(_providers).Create().Tempo;
    }

    public void Dispose() => _engine.Dispose();

    private ScratchDataProvider Load()
    {
        _deck.AttachEngine(_engine, new AudioFormat { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 });
        _deck.Load("key-lock-test.wav", new float[4 * Rate * 2], Rate);
        return _providers.LastScratch!;
    }

    [Fact]
    public void Deck_starts_key_locked()
    {
        Assert.True(new TestDeckFactory().Create().Tempo.KeyLock);
        Assert.True(Load().KeyLockRequested);
    }

    [Fact]
    public void Scratch_bypasses_key_lock_and_release_restores_it()
    {
        var provider = Load();

        _deck.ScratchRate(-1.0);
        Assert.False(provider.KeyLockRequested);
        Assert.Equal(-1f, provider.RequestedSpeed);

        // Turning Key lock off and on again mid-scratch does not reach the provider.
        _deck.KeyLock = false;
        _deck.KeyLock = true;
        Assert.False(provider.KeyLockRequested);

        _deck.EndScratch();
        Assert.True(provider.KeyLockRequested);
        Assert.Equal(_deck.PlaybackSpeed, provider.RequestedSpeed);
    }

    [Fact]
    public void Toggling_key_lock_reaches_the_provider()
    {
        var provider = Load();

        _deck.KeyLock = false;
        Assert.False(provider.KeyLockRequested);
        _deck.KeyLock = true;
        Assert.True(provider.KeyLockRequested);
    }

    [Fact]
    public void StemSwitch_keeps_key_lock_and_speed()
    {
        Load();
        _deck.TempoPosition = 0.5 + 0.05 / (2 * _deck.TempoRange);   // 1.05x
        Assert.Equal(1.05f, _deck.PlaybackSpeed, 1e-4f);

        var stem = new float[4 * Rate * 2];
        var stemSamples = new StemSamples(stem, stem, stem, stem);
        _deck.Loading.SwitchToStemMode(_deck.Loading.BuildStemProvider(stemSamples), stemSamples);

        var stems = _providers.LastStems!;
        Assert.Same(stems, ((SoundFlowDeckPlayback)_deck.Playback).StemProvider);
        Assert.Equal(_deck.PlaybackSpeed, stems.RequestedSpeed);
        Assert.True(stems.KeyLockRequested);
    }
}
