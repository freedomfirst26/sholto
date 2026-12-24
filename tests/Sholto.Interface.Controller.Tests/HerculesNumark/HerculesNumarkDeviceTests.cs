using Sholto.Data.Surface;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.HerculesNumark;

/// <summary>Holds a device's mapping to its <see cref="ExpectedMessages"/>, over every channel, note and control there is:
/// each expected message on both decks does its job, and every other one, decks 3 and 4 and every other device's own
/// messages included, does nothing. No test here says that a real unit sends these: nobody has checked one.</summary>
public abstract class HerculesNumarkDeviceTests(IControllerMapping mapping, ExpectedMessages expected)
{
    private readonly IControllerMapping _mapping = mapping;
    private readonly ExpectedMessages _expected = expected;

    [Fact]
    public void It_is_experimental_and_known_by_its_model_name()
    {
        Assert.Equal(_expected.Name, _mapping.DeviceNameMatch);
        Assert.Equal(_expected.SoundCard, _mapping.AudioDeviceNameMatches);
        Assert.True(_mapping.IsExperimental);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Every_note_does_its_job_and_no_other_does_anything(bool isDown)
    {
        var expected = isDown ? _expected.Presses : _expected.Releases;
        for (var channel = 1; channel <= 16; channel++)
            for (var note = 0; note < 128; note++)
            {
                var actual = _mapping.Translate(new NoteEvent(channel, note, isDown ? 127 : 0, isDown));
                Assert.True(Equals(expected.GetValueOrDefault((channel, note)), actual), $"channel {channel} note 0x{note:X2}: {actual}");
            }
    }

    [Fact]
    public void Every_control_does_its_job_from_its_high_byte_and_no_other_does_anything()
    {
        for (var channel = 1; channel <= 16; channel++)
            for (var control = 0; control < 128; control++)
                for (var value = 0; value < 128; value++)
                {
                    var expected = _expected.Controls.GetValueOrDefault((channel, control))?.Invoke(value);
                    var actual = _mapping.Translate(new CcEvent(channel, control, value));
                    Assert.True(Equals(expected, actual), $"channel {channel} control 0x{control:X2} value {value}: {actual}");
                }
    }

    [Fact]
    public void Its_buttons_light_with_their_own_message_and_nothing_else_is_lit()
    {
        for (var deck = 0; deck < 4; deck++)
            foreach (var function in Enum.GetValues<LightFunction>())
                for (var index = 0; index < 8; index++)
                {
                    var light = new ControllerLight(deck, function, index);
                    var message = _expected.Lights.GetValueOrDefault((deck, function));
                    Assert.Equal(Lit(message, 0x7F), _mapping.RenderLight(light, true));
                    Assert.Equal(Lit(message, _expected.LightOff), _mapping.RenderLight(light, false));
                }
    }

    [Fact]
    public void Its_pads_light_with_their_own_message_and_nothing_else_is_lit()
    {
        for (var deck = 0; deck < 4; deck++)
            foreach (var page in Enum.GetValues<PadPage>())
                for (var pad = 0; pad < 9; pad++)
                {
                    var message = _expected.PadLights.GetValueOrDefault((deck, page, pad));
                    Assert.Equal(Lit(message, 0x7F), _mapping.RenderPadLight(deck, page, pad, PadLight.On));
                    Assert.Equal(Lit(message, _expected.LightOff), _mapping.RenderPadLight(deck, page, pad, PadLight.Off));
                }
    }

    [Fact]
    public void Only_a_known_start_up_message_is_sent_and_no_meter_or_forced_pad_page()
    {
        Assert.Equal(_expected.StartUp, _mapping.StartupInit());
        Assert.Null(_mapping.RenderLevelMeter(0, 1.0));
        Assert.Null(_mapping.RenderPadMode(0, PadPage.HotCue));
    }

    private byte[]? Lit(byte[]? message, byte value) => message is null ? null : [.. message, value];
}
