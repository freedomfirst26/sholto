using Sholto.Interface.Controller.Mappings;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Tests.HerculesNumark;

/// <summary>A Hercules or Numark unit is found by its own whole name. A later version of it, or a sister model, is not.</summary>
public class HerculesNumarkNameTests
{
    private readonly MappingRegistry _registry = new(new ControllerMappingCatalog(new ControllerMappingsOptions()).Mappings);

    [Theory]
    [InlineData(" 1 [I200           ]: USB-Audio - DJControl Inpulse 200", "DJControl Inpulse 200")]
    [InlineData(" 1 [I300           ]: USB-Audio - DJControl Inpulse 300", "DJControl Inpulse 300")]
    [InlineData(" 1 [I500           ]: USB-Audio - Hercules DJControl Inpulse 500", "DJControl Inpulse 500")]
    [InlineData(" 1 [Starlight      ]: USB-Audio - DJControl Starlight", "DJControl Starlight")]
    [InlineData(" 1 [FX             ]: USB-Audio - MixTrack Pro FX", "Mixtrack Pro FX")]
    [InlineData(" 1 [FX             ]: USB-Audio - MixTrack Platinum FX", "Mixtrack Platinum FX")]
    [InlineData(" 1 [Mix            ]: USB-Audio - Party Mix", "Party Mix")]
    public void Each_unit_is_found_by_its_name(string card, string model) =>
        Assert.Equal(model, _registry.FindForDevice(card)?.DeviceNameMatch);

    [Theory]
    [InlineData(" 1 [MK2            ]: USB-Audio - DJControl Inpulse 200 MK2")]
    [InlineData(" 1 [Mk2            ]: USB-Audio - DJControl Inpulse 300 Mk2")]
    [InlineData(" 1 [MK2            ]: USB-Audio - DJControl_Inpulse_300_MK2")]
    [InlineData(" 1 [MKII           ]: USB-Audio - DJControl Inpulse 500 MKII")]
    [InlineData(" 1 [T7             ]: USB-Audio - DJControl Inpulse T7")]
    [InlineData(" 1 [MKII           ]: USB-Audio - Party Mix MKII")]
    [InlineData(" 1 [II             ]: USB-Audio - Party Mix II")]
    [InlineData(" 1 [Live           ]: USB-Audio - Party Mix Live")]
    [InlineData(" 1 [Pro            ]: USB-Audio - Party Mix Pro")]
    [InlineData(" 1 [Pro            ]: USB-Audio - Mixtrack Pro")]
    [InlineData(" 1 [Platinum       ]: USB-Audio - Mixtrack Platinum")]
    public void A_later_version_or_a_sister_model_is_not_taken_for_it(string card) => Assert.Null(_registry.FindForDevice(card));

    [Theory]
    [InlineData("Mixtrack Pro FX")]
    [InlineData("Mixtrack Platinum FX")]
    public void A_mixtrack_is_asked_who_it_is_once_connected(string model)
    {
        var opener = new NamedMidiPortOpener();
        var port = opener.PluggedIn[model] = new FakeRawMidiPort();
        using var manager = new MidiManager(_registry, opener, new RecordingLogFactory());

        Assert.True(manager.Connect());

        Assert.Equal([0xF0, 0x7E, 0x00, 0x06, 0x01, 0xF7], Assert.Single(port.Sent));
    }

    [Theory]
    [InlineData("DJControl Inpulse 200")]
    [InlineData("DJControl Inpulse 300")]
    [InlineData("DJControl Inpulse 500")]
    [InlineData("DJControl Starlight")]
    [InlineData("Party Mix")]
    public void The_others_are_sent_nothing_at_the_start(string model)
    {
        var opener = new NamedMidiPortOpener();
        var port = opener.PluggedIn[model] = new FakeRawMidiPort();
        using var manager = new MidiManager(_registry, opener, new RecordingLogFactory());

        Assert.True(manager.Connect());

        Assert.Empty(port.Sent);
    }
}
