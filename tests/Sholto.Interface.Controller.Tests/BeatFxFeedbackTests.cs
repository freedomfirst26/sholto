using Sholto.Interface.Controller.Model;
using Sholto.Interface.Controller.PlayLights;
using Sholto.TestSupport.Allocation;
using Sholto.Data.BeatFx;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.Interface.Controller.Tests;

/// <summary>The FX ON/OFF LED follows the App's <see cref="BeatFxChanged"/>, through the real controller and the
/// DDJ-FLX4 mapping down to the bytes.</summary>
public class BeatFxFeedbackTests
{
    private readonly FakeMidiConnection _midi = new();
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly ManualFrameClock _clock = new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

    private static BeatFxChanged State(bool on) =>
        new("echo", "Echo", 0, 4, 0.5, 0.5, on, BeatFxChannel.Both);

    private ControllerFeedback Make(ControllerSurface controller)
    {
        var feedback = new ControllerFeedback(controller, _bus, new LoopLightBlinker(controller, _clock), new NullPlayLightChase(controller));
        feedback.Subscribe();
        return feedback;
    }

    private bool Wrote(params byte[] bytes) => _midi.Sent.Any(s => s.SequenceEqual(bytes));

    [Fact]
    public void On_lights_the_fx_on_off_button()
    {
        using var controller = new ControllerSurface(_midi);
        using var _ = Make(controller);
        _bus.Publish(State(on: true));
        Assert.True(Wrote(0x94, 0x47, 0x7F));
    }

    [Fact]
    public void Off_darkens_it()
    {
        using var controller = new ControllerSurface(_midi);
        using var _ = Make(controller);
        _bus.Publish(State(on: true));
        _midi.Sent.Clear();
        _bus.Publish(State(on: false));
        Assert.True(Wrote(0x94, 0x47, 0x00));
    }

    [Fact]
    public void Reapply_repaints_the_light()
    {
        var surface = new RecordingControlSurface();
        using var feedback = new ControllerFeedback(surface, _bus, new LoopLightBlinker(surface, _clock), new NullPlayLightChase(surface));
        feedback.Subscribe();
        _bus.Publish(State(on: true));
        surface.BeatFxOn = false;
        feedback.Reapply();
        Assert.True(surface.BeatFxOn);
    }

    private sealed class ThrowingFailureSink : IHandlerFailureSink
    {
        public void Report(in HandlerFailure failure) => throw failure.Exception;
    }
}
