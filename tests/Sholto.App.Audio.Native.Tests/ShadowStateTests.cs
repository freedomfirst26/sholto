using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Native;
using Sholto.Data.Effects;
using Sholto.Data.Health;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>What was asked for is answered until the engine has applied it.</summary>
public sealed class ShadowStateTests
{
    private readonly NativeHarness _harness = new();

    [Fact]
    public void A_seek_reads_back_at_once_and_the_engine_answers_once_it_has_applied_it()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Deck.Seek(TimeSpan.FromSeconds(0.5));
        Assert.Equal(48_000, _harness.Deck.PositionSamples);

        _harness.Apply(position: 48_960.5);
        Assert.Equal(48_960, _harness.Deck.PositionSamples);
    }

    [Fact]
    public void A_fresh_load_is_at_the_start_and_paused_whatever_the_engine_still_shows()
    {
        _harness.Api.Decks[0] = new NativeDeckSnapshot(0, 5_000, true);

        _harness.Deck.LoadTrack(_harness.Track());

        Assert.Equal(0, _harness.Deck.PositionSamples);
        Assert.False(_harness.Deck.IsPlaying);
        Assert.Equal(96_000, _harness.Deck.LengthSamples);
        Assert.Equal(1.0, _harness.Deck.DurationSeconds);
    }

    [Fact]
    public void Play_is_answered_at_once_and_the_end_of_a_track_comes_from_the_engine()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Deck.Play();
        Assert.True(_harness.Deck.IsPlaying);

        _harness.Apply(position: 96_000, playing: false);
        Assert.False(_harness.Deck.IsPlaying);
    }

    [Fact]
    public void End_of_track_is_raised_from_the_pump()
    {
        var ended = 0;
        _harness.Deck.EndOfTrack += () => ended++;
        _harness.Api.Events.Enqueue(new sh_event { kind = NativeMethods.SH_EV_END_OF_TRACK, deck = 0 });

        _harness.Frame();

        Assert.Equal(1, ended);
    }

    [Fact]
    public void A_fault_tells_the_DJ()
    {
        _harness.Api.Events.Enqueue(new sh_event { kind = NativeMethods.SH_EV_FAULT });

        _harness.Frame();

        Assert.IsType<AudioEngineNotice>(Assert.Single(_harness.Events.Published));
        Assert.Contains(_harness.Logs.Lines, line => line.Message.Contains("a planted fault", StringComparison.Ordinal));
    }

    [Fact]
    public void A_new_sound_thread_is_promoted_once()
    {
        _harness.Api.Engine = new NativeEngineSnapshot(0, 0, 0, 0, 4242, false, 0, 0);

        _harness.Frame();
        _harness.Frame();

        Assert.Equal([4242], _harness.Promoter.Promoted);
    }

    [Fact]
    public void The_beat_gate_gets_the_faders_speed_and_not_the_scratchs()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Deck.SetTempoSpeed(1.06f);
        _harness.Api.Calls.Clear();

        _harness.Deck.SetSpeed(-3f);

        Assert.Equal(["speed 0 -3"], _harness.Api.Calls);
    }

    [Fact]
    public void Loop_and_stem_gain_wait_for_stems()
    {
        _harness.Deck.LoadTrack(_harness.Track());
        _harness.Api.Calls.Clear();

        _harness.Deck.SetLoop(new LoopRegion(0, 4_800));
        _harness.Deck.SetStemGain(1, 0f);

        Assert.Empty(_harness.Api.Calls);
    }

    [Fact]
    public void Effects_are_sent_by_their_place_in_the_chain()
    {
        _harness.Api.Calls.Clear();

        _harness.Deck.SetEffectParam(DeckEffectIds.Echo, 0, 1);
        _harness.Deck.SetEffectParam("no-such-effect", 0, 1);
        _harness.Deck.SetEffectTempo(124, includeEcho: false);

        Assert.Equal(["param 0 2 0 1", "tempo 0 124"], _harness.Api.Calls);
    }

    [Fact]
    public void A_reset_effect_is_not_switched_on_again_on_a_new_engine()
    {
        _harness.Deck.SetEffectParam(DeckEffectIds.Echo, 0, 1);
        _harness.Deck.ResetEffect(DeckEffectIds.Echo);
        _harness.Api.Calls.Clear();

        _harness.Session.Restart();

        Assert.DoesNotContain("param 0 2 0 1", _harness.Api.Calls);
    }

    [Fact]
    public void Recording_counts_are_zero_until_the_engine_has_armed()
    {
        var recorder = new NativeMixRecorder(_harness.Session);
        _harness.Session.Join(recorder);
        _harness.Api.Engine = new NativeEngineSnapshot(0, 0, 0, 0, 0, false, 999, 9);
        recorder.Arm(new NativeTapRing(recorder));

        Assert.Equal(0, recorder.CapturedFrames);
        Assert.Equal(0, recorder.Read(new float[64]));

        _harness.Api.Engine = new NativeEngineSnapshot(_harness.Api.LastSeq, 0, 0, 0, 0, false, 480, 2);
        Assert.Equal(480, recorder.CapturedFrames);
        Assert.Equal(2, recorder.DroppedFrames);
        Assert.Equal(64, recorder.Read(new float[64]));
    }
}
