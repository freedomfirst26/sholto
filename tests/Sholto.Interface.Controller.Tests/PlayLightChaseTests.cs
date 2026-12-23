using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Controller.Model;
using Sholto.Interface.Controller.PlayLights;

namespace Sholto.Interface.Controller.Tests;

public class PlayLightChaseTests
{
    private readonly RecordingControlSurface _surface = new();
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly ManualFrameClock _clock = new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    private ControllerFeedback Make()
    {
        var options = Options.Create(new PlayLightChaseOptions());
        var chase = new PlayLightChase(_surface, new PlayLightPattern(options), new PlayLightHandover(options), options);
        var feedback = new ControllerFeedback(_surface, _bus, new LoopLightBlinker(chase, _clock), chase);
        feedback.Subscribe();
        // 120 BPM, first downbeat at 0, no sections.
        _bus.Publish(new DeckSectionsChanged(0, [], new DeckPhraseGrid(0, 8), 0, 2.0, 100));
        return feedback;
    }

    private void At(double seconds) => _bus.Publish(new DeckFrame(0, 0, seconds, 1, false, false, -1));

    private (bool In, bool Out, bool Sync) Lights => (_surface.LoopIn[0], _surface.LoopOut[0], _surface.BeatSync[0]);

    [Fact]
    public void Stopped_restores_the_lights_at_once()
    {
        using var _ = Make();
        _bus.Publish(new DeckPlayStateChanged(0, PlayPhase.Playing, false));
        At(0.1);
        Assert.Equal((true, false, false), Lights);
        At(1.1);   // beat 3
        Assert.Equal((false, false, true), Lights);
        At(0.6);   // seek back to beat 2
        Assert.Equal((false, true, false), Lights);
        _bus.Publish(new DeckPlayStateChanged(0, PlayPhase.Stopped, false));
        Assert.Equal((false, false, false), Lights);
        At(0.1);
        Assert.Equal((false, false, false), Lights);
    }

    [Fact]
    public void A_loop_and_a_pending_in_keep_in_and_out()
    {
        using var _ = Make();
        _bus.Publish(new DeckPlayStateChanged(0, PlayPhase.Playing, false));
        _bus.Publish(new DeckLoopChanged(0, true, 0, 2));
        At(1.6);   // beat 4
        Assert.Equal((true, true, false), Lights);
        _bus.Publish(new DeckLoopChanged(0, false, 0, 0));
        Assert.Equal((false, false, false), Lights);
        _bus.Publish(new DeckLoopEditChanged(0, 1.0, LoopEdge.None));
        At(0.6);   // beat 2: OUT stays dark, IN blinks as pending
        Assert.Equal((true, false, false), Lights);
    }

    [Fact]
    public void The_end_of_track_flash_wins_on_beat_sync()
    {
        using var _ = Make();
        _bus.Publish(new DeckPlayStateChanged(0, PlayPhase.Ending, true));
        At(0.1);   // beat 1
        Assert.Equal((true, false, true), Lights);
        _bus.Publish(new DeckPlayStateChanged(0, PlayPhase.Ending, false));
        At(1.1);   // beat 3
        Assert.Equal((false, false, false), Lights);
    }

    [Fact]
    public void Only_a_changed_light_is_written()
    {
        using var _ = Make();
        _bus.Publish(new DeckPlayStateChanged(0, PlayPhase.Playing, false));
        At(0.1);
        var writes = _surface.Writes;
        At(0.2);
        At(0.3);
        Assert.Equal(writes, _surface.Writes);
    }

    private sealed class ThrowingFailureSink : IHandlerFailureSink
    {
        public void Report(in HandlerFailure failure) => throw failure.Exception;
    }
}
