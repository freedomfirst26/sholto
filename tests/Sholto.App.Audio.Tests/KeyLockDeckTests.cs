using Sholto.App.Audio.Playback;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Scratching;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests;

/// <summary>The deck arbitrates Key lock against scratching the way it arbitrates speed: it starts key-locked, a
/// scratch plays as vinyl and hands Key lock back on release, and stems landing mid-play keep both the speed and
/// Key lock. A real <see cref="Deck"/> from <see cref="TestDeckFactory"/>, on the sound engine with no sound
/// card, loaded from memory.</summary>
public sealed class KeyLockDeckTests : IDisposable
{
    private const int Rate = 48000;
    private readonly OfflineEngine _engine = new();
    private readonly SpyDeckPlaybackFactory _playbacks;
    private readonly Deck _deck;

    public KeyLockDeckTests()
    {
        _playbacks = new SpyDeckPlaybackFactory(_engine);
        _deck = (Deck)new TestDeckFactory(_playbacks).Create().Tempo;
    }

    public void Dispose() => _engine.Dispose();

    private SpyDeckPlayback Load()
    {
        _engine.Start();
        _deck.Load("key-lock-test.wav", new float[4 * Rate * 2], Rate);
        return _playbacks.Last!;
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
        var playback = Load();

        _deck.ScratchRate(-1.0);
        Assert.False(playback.KeyLockRequested);
        Assert.Equal(-1f, playback.RequestedSpeed);

        // Turning Key lock off and on again mid-scratch does not reach the playback.
        _deck.KeyLock = false;
        _deck.KeyLock = true;
        Assert.False(playback.KeyLockRequested);

        _deck.EndScratch();
        Assert.True(playback.KeyLockRequested);
        Assert.Equal(_deck.PlaybackSpeed, playback.RequestedSpeed);
    }

    [Fact]
    public void Toggling_key_lock_reaches_the_provider()
    {
        var playback = Load();

        _deck.KeyLock = false;
        Assert.False(playback.KeyLockRequested);
        _deck.KeyLock = true;
        Assert.True(playback.KeyLockRequested);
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

        var spy = _playbacks.Last!;
        var stems = spy.Prepared!;
        Assert.Same(stems, spy.SwitchedIn);
        Assert.Equal(_deck.PlaybackSpeed, stems.RequestedSpeed);
        Assert.True(stems.KeyLockRequested);
    }
}
