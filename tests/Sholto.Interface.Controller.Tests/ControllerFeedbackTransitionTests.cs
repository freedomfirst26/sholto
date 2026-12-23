using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;
using Sholto.Interface.Controller.Model;
using Sholto.Interface.Controller.PlayLights;

namespace Sholto.Interface.Controller.Tests;

/// <summary>PLAY on the deck queued for a phrase transition blinks with the transition's blink phase until the line,
/// then hands back to the deck's own play state.</summary>
public class ControllerFeedbackTransitionTests
{
    private readonly RecordingControlSurface _surface = new();
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly ManualFrameClock _clock = new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    private ControllerFeedback Make()
    {
        var feedback = new ControllerFeedback(_surface, _bus, new LoopLightBlinker(_surface, _clock), new NullPlayLightChase(_surface));
        feedback.Subscribe();
        return feedback;
    }

    private TransitionChanged Stage(TransitionStage stage, bool flashOn, int from = 0, int to = 1) =>
        new(stage, from, to, 32, 0, 8, 3, 0, flashOn, TransitionRefusal.None);

    [Fact]
    public void Play_light_blinks_on_the_incoming_deck_while_queued()
    {
        using var _ = Make();
        _bus.Publish(new DeckPlayStateChanged(0, PlayPhase.Playing, false));

        _bus.Publish(Stage(TransitionStage.Armed, flashOn: true));
        Assert.True(_surface.Play[1]);
        _bus.Publish(Stage(TransitionStage.Armed, flashOn: false));
        Assert.False(_surface.Play[1]);
        Assert.True(_surface.Play[0]);   // the outgoing deck's PLAY is left alone
    }

    [Fact]
    public void Pre_roll_keeps_blinking_even_though_the_incoming_deck_now_plays()
    {
        using var _ = Make();
        _bus.Publish(Stage(TransitionStage.Armed, flashOn: true));
        _bus.Publish(Stage(TransitionStage.PreRoll, flashOn: false));
        _bus.Publish(new DeckPlayStateChanged(1, PlayPhase.Playing, false));
        Assert.False(_surface.Play[1]);
        Assert.True(_surface.BeatSync[1]);   // BEAT SYNC still follows the play state
        _bus.Publish(Stage(TransitionStage.PreRoll, flashOn: true));
        Assert.True(_surface.Play[1]);
    }

    [Theory]
    [InlineData(TransitionStage.Running, true)]
    [InlineData(TransitionStage.Done, true)]
    [InlineData(TransitionStage.Cancelled, false)]
    public void Play_light_returns_to_play_state_after_the_line(TransitionStage end, bool playing)
    {
        using var _ = Make();
        _bus.Publish(Stage(TransitionStage.Armed, flashOn: !playing));
        _bus.Publish(new DeckPlayStateChanged(1, playing ? PlayPhase.Playing : PlayPhase.Stopped, false));
        _bus.Publish(Stage(end, flashOn: !playing));
        Assert.Equal(playing, _surface.Play[1]);
    }

    [Fact]
    public void Idle_hands_back_the_deck_that_was_queued()
    {
        using var _ = Make();
        _bus.Publish(Stage(TransitionStage.Armed, flashOn: true));
        _bus.Publish(new TransitionChanged(TransitionStage.Idle, -1, -1, 0, 0, 0, 0, 0, false, TransitionRefusal.None));
        Assert.False(_surface.Play[1]);
    }

    [Fact]
    public void Reapply_repaints_the_blink_phase_on_the_queued_deck()
    {
        using var feedback = Make();
        _bus.Publish(new DeckPlayStateChanged(1, PlayPhase.Playing, false));
        _bus.Publish(Stage(TransitionStage.PreRoll, flashOn: false));
        _surface.Play[1] = true;
        feedback.Reapply();
        Assert.False(_surface.Play[1]);
    }

    private sealed class ThrowingFailureSink : IHandlerFailureSink
    {
        public void Report(in HandlerFailure failure) => throw failure.Exception;
    }
}
