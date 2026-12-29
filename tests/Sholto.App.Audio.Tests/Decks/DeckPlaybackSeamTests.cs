using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.TestSupport.Decks;
using Xunit;

namespace Sholto.App.Audio.Tests.Decks;

/// <summary>What a <see cref="Deck"/> asks of its <c>IDeckPlayback</c>, against a fake one: the whole of the seam between the
/// deck's control code and its sound.</summary>
public sealed class DeckPlaybackSeamTests
{
    private const int Rate = 48000;

    private readonly RecordingDeckPlayback _playback = new();
    private readonly Deck _deck;

    public DeckPlaybackSeamTests()
    {
        _deck = (Deck)new TestDeckFactory(new RecordingDeckPlaybackFactory(_playback)).Create().Tempo;
    }

    private void Load()
    {
        _deck.Load("seam-test.wav", new float[10 * Rate * 2], Rate);
        _playback.Calls.Clear();
    }

    private StemSamples Stems()
    {
        var silent = new float[10 * Rate * 2];
        return new StemSamples(silent, silent, silent, silent);
    }

    [Fact]
    public void Loading_takes_the_old_track_off_then_loads_and_sets_speed_and_key_lock()
    {
        _deck.Load("seam-test.wav", new float[Rate * 2], Rate);

        Assert.Equal(["unload", "load", "speed 1", "keyLock True"], _playback.Calls);
    }

    [Fact]
    public void Play_and_pause_go_to_the_playback()
    {
        Load();

        _deck.TogglePlay();
        _deck.TogglePlay();

        Assert.Equal(["play", "pause"], _playback.Calls);
    }

    [Fact]
    public void Seeks_are_taken_from_the_playheads_position_and_clamped()
    {
        Load();
        _playback.PositionSamples = 2 * Rate * 2;   // 2 s

        _deck.SeekRelative(1.5);
        _deck.SeekRelative(-5);
        _deck.SeekToFraction(0.5);

        Assert.Equal(["seek 3.5", "seek 0", "seek 5"], _playback.Calls);
    }

    [Fact]
    public void A_scratch_starts_a_parked_deck_as_vinyl_and_hands_it_back_on_release()
    {
        Load();
        _playback.PositionSamples = Rate * 2;   // 1 s

        _deck.ScratchRate(-1.0);
        _deck.EndScratch();

        Assert.Equal(["play", "keyLock False", "speed -1", "speed 1", "keyLock True", "seek 1", "pause"], _playback.Calls);
    }

    [Fact]
    public void Stems_get_gains_speed_and_key_lock_before_they_are_switched_in()
    {
        Load();
        var stems = Stems();

        var prepared = _deck.Loading.BuildStemProvider(stems);
        _deck.Loading.SwitchToStemMode(prepared, stems);

        Assert.Equal(["stems speed 1", "stems keyLock True", "switchToStems"], _playback.Calls);
        Assert.True(_deck.StemsLoaded);
    }

    [Fact]
    public void A_loop_is_set_and_cleared_on_the_playback()
    {
        Load();
        var stems = Stems();
        _deck.Loading.SwitchToStemMode(_deck.Loading.BuildStemProvider(stems), stems);
        _playback.Calls.Clear();

        _deck.EngageLoop(1.0, 2.0, 2);
        _deck.ExitLoop();

        Assert.Equal([$"loop {Rate * 2} {Rate * 4}", "loop off"], _playback.Calls);
    }
}
