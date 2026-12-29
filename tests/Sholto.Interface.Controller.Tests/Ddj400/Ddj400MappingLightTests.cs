using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.Ddj400;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.Ddj400;

/// <summary>The bytes that light the DDJ-400, and the outputs left out because the sources do not settle them.</summary>
public class Ddj400MappingLightTests
{
    private readonly Ddj400Mapping _mapping = new();

    [Theory]
    [InlineData(LightFunction.Play, 0x0B)]
    [InlineData(LightFunction.TransportCue, 0x0C)]
    [InlineData(LightFunction.Cue, 0x54)]
    [InlineData(LightFunction.BeatSync, 0x58)]
    [InlineData(LightFunction.LoopIn, 0x10)]
    [InlineData(LightFunction.LoopOut, 0x11)]
    public void A_deck_button_lights_with_its_own_note(LightFunction function, byte note)
    {
        Assert.Equal([0x90, note, 0x7F], _mapping.RenderLight(new ControllerLight(0, function), true));
        Assert.Equal([0x90, note, 0x00], _mapping.RenderLight(new ControllerLight(0, function), false));
        Assert.Equal([0x91, note, 0x7F], _mapping.RenderLight(new ControllerLight(1, function), true));
    }

    [Fact]
    public void Master_cue_and_track_loaded_have_their_own_status()
    {
        Assert.Equal([0x96, 0x63, 0x7F], _mapping.RenderLight(new ControllerLight(0, LightFunction.MasterCue), true));
        Assert.Equal([0x9F, 0x00, 0x7F], _mapping.RenderLight(new ControllerLight(0, LightFunction.TrackLoaded), true));
        Assert.Equal([0x9F, 0x01, 0x7F], _mapping.RenderLight(new ControllerLight(1, LightFunction.TrackLoaded), true));
    }

    [Theory]
    [InlineData(PadPage.HotCue, 0x1B, 0x00)]
    [InlineData(PadPage.PadFx1, 0x1E, 0x10)]
    [InlineData(PadPage.BeatJump, 0x20, 0x20)]
    [InlineData(PadPage.Sampler, 0x22, 0x30)]
    [InlineData(PadPage.Keyboard, 0x69, 0x40)]
    [InlineData(PadPage.PadFx2, 0x6B, 0x50)]
    [InlineData(PadPage.BeatLoop, 0x6D, 0x60)]
    [InlineData(PadPage.KeyShift, 0x6F, 0x70)]
    public void Each_page_lights_its_button_and_its_pads(PadPage page, byte button, byte firstPad)
    {
        Assert.Equal([0x90, button, 0x7F], _mapping.RenderLight(new ControllerLight(0, LightFunction.PadMode, (int)page), true));
        Assert.Equal([0x91, button, 0x00], _mapping.RenderLight(new ControllerLight(1, LightFunction.PadMode, (int)page), false));
        Assert.Equal([0x97, firstPad, 0x7F], _mapping.RenderPadLight(0, page, 0, PadLight.On));
        Assert.Equal([0x99, (byte)(firstPad + 7), 0x00], _mapping.RenderPadLight(1, page, 7, PadLight.Off));
    }

    [Fact]
    public void A_light_that_does_not_exist_sends_nothing()
    {
        Assert.Null(_mapping.RenderLight(new ControllerLight(2, LightFunction.Play), true));
        Assert.Null(_mapping.RenderLight(new ControllerLight(0, LightFunction.PadMode, 8), true));
        Assert.Null(_mapping.RenderPadLight(2, PadPage.HotCue, 0, PadLight.On));
        Assert.Null(_mapping.RenderPadLight(0, PadPage.HotCue, 8, PadLight.On));
    }

    [Fact]
    public void The_meter_a_start_up_message_and_a_forced_pad_page_are_left_out()
    {
        IControllerMapping mapping = _mapping;

        Assert.Null(mapping.RenderLevelMeter(0, 1.0));
        Assert.Null(mapping.StartupInit());
        Assert.Null(mapping.RenderPadMode(0, PadPage.Sampler));
    }

    [Fact]
    public void Only_the_ddj400_is_experimental()
    {
        Assert.True(_mapping.IsExperimental);
        IControllerMapping flx4 = new Mappings.DdjFlx4.DdjFlx4Mapping();
        Assert.False(flx4.IsExperimental);
    }
}
