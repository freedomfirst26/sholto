using Sholto.Data.PadEffects;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Tests.Pipeline;

namespace Sholto.Interface.Controller.Tests;

/// <summary>The controller's BEAT FX section has no job in Sholto, except BEAT ◀ ▶, which set the length of a pad effect.
/// FX ON/OFF is checked on both channels it has been seen on (Mixxx's 5, and 6 captured on hardware).</summary>
public class UnusedBeatFxSectionTests
{
    private const int SectionChannel = 5;
    private const int CapturedOnOffChannel = 6;
    private const int LevelDepthControl = 0x02;
    private const int LevelDepthLsbControl = 0x22;

    private readonly Flx4PipelineRig _flx4 = new();

    [Theory]
    [InlineData(SectionChannel, 0x63)]       // FX SELECT
    [InlineData(SectionChannel, 0x64)]       // SHIFT + FX SELECT
    [InlineData(SectionChannel, 0x47)]       // FX ON/OFF
    [InlineData(SectionChannel, 0x43)]       // SHIFT + FX ON/OFF (RELEASE FX)
    [InlineData(CapturedOnOffChannel, 0x47)]
    [InlineData(CapturedOnOffChannel, 0x43)]
    [InlineData(SectionChannel, 0x10)]       // CH SELECT 1
    [InlineData(SectionChannel, 0x11)]       // CH SELECT 2
    [InlineData(SectionChannel, 0x14)]       // CH SELECT 1&2
    public void The_buttons_and_the_switch_send_no_command(int channel, int note)
    {
        Assert.Null(_flx4.Down(channel, note));
        Assert.Null(_flx4.Up(channel, note));

        _flx4.Run(new ControllerEvent.DeckShift(0, true));
        Assert.Empty(_flx4.Send(channel, note));
        Assert.Empty(_flx4.Send(channel, note, down: false));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(64)]
    [InlineData(127)]
    public void Level_depth_sends_no_command(int value)
    {
        Assert.Null(_flx4.Mapping.Translate(new CcEvent(SectionChannel, LevelDepthControl, value)));
        Assert.Null(_flx4.Mapping.Translate(new CcEvent(SectionChannel, LevelDepthLsbControl, value)));
    }

    [Theory]
    [InlineData(0x4A, -1)]
    [InlineData(0x4B, +1)]
    public void The_beat_arrows_change_the_length_of_a_held_pad_effect(int note, int steps)
    {
        _flx4.Run(new ControllerEvent.ReverbHold(1, true));

        var change = Assert.IsType<ChangePadEffectLength>(Assert.Single(_flx4.Send(SectionChannel, note)));
        Assert.Equal((-1, steps), (change.Deck, change.Steps));
    }
}
