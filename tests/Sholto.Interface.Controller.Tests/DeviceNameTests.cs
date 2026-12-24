using Sholto.Interface.Controller.Mappings;
using Sholto.Interface.Controller.Mappings.Ddj400;
using Sholto.Interface.Controller.Mappings.DdjFlx4;

namespace Sholto.Interface.Controller.Tests;

/// <summary>No supported controller takes a card that is another's, even when one name is the start of the other.</summary>
public class DeviceNameTests
{
    private readonly MappingRegistry _registry = new(new ControllerMappingCatalog(new ControllerMappingsOptions()).Mappings);
    private readonly ModelNameMatcher _names = new();

    [Fact]
    public void The_supported_devices_in_order_of_preference()
    {
        Assert.Equal(
            ["DDJ-FLX4", "DDJ-400", "DDJ-SB3", "DDJ-SR2", "DDJ-SX3", "DDJ-FLX10", "DDJ-1000", "DDJ-FLX6", "DDJ-800", "DDJ-1000SRT", "DDJ-200",
             "DJControl Inpulse 300", "DJControl Inpulse 200", "DJControl Inpulse 500", "DJControl Starlight",
             "Mixtrack Pro FX", "Mixtrack Platinum FX", "Party Mix"],
            _registry.Mappings.Select(m => m.DeviceNameMatch));
        Assert.IsType<DdjFlx4Mapping>(_registry.Mappings[0]);
        Assert.IsType<Ddj400Mapping>(_registry.Mappings[1]);
    }

    [Fact]
    public void Each_devices_card_is_its_own_and_no_others()
    {
        foreach (var device in _registry.Mappings)
        {
            var card = $" 2 [{device.DeviceNameMatch.Replace("-", "")}]: USB-Audio - {device.DeviceNameMatch}";
            Assert.Same(device, _registry.FindForDevice(card));
            Assert.Equal([device], _registry.Mappings.Where(other => _names.Matches(card, other.DeviceNameMatch)));
        }
    }

    /// <summary>With the DDJ-FLX4 out of it (its card is found by the maker's name too), no device's sound card fragment
    /// is part of another device's name.</summary>
    [Fact]
    public void No_sound_card_name_is_part_of_another_devices_name()
    {
        foreach (var device in _registry.Mappings)
            foreach (var fragment in device.AudioDeviceNameMatches)
                Assert.All(
                    _registry.Mappings.Where(other => other != device),
                    other => Assert.DoesNotContain(fragment, other.DeviceNameMatch, StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData(" 1 [DDJ1000SRT     ]: USB-Audio - DDJ-1000SRT", "DDJ-1000SRT")]
    [InlineData(" 1 [DDJ1000        ]: USB-Audio - DDJ-1000", "DDJ-1000")]
    [InlineData(" 1 [DDJFLX6GT      ]: USB-Audio - DDJ-FLX6-GT", "DDJ-FLX6")]
    [InlineData(" 1 [DDJSB3         ]: USB-Audio - DDJ-SB3", "DDJ-SB3")]
    [InlineData(" 1 [DDJSB          ]: USB-Audio - DDJ-SB", null)]
    [InlineData(" 1 [DDJSB2         ]: USB-Audio - DDJ-SB2", null)]
    [InlineData(" 1 [DDJSX2         ]: USB-Audio - DDJ-SX2", null)]
    [InlineData(" 1 [DDJFLX2        ]: USB-Audio - DDJ-FLX2", null)]
    public void Names_that_look_alike_are_told_apart(string card, string? model) =>
        Assert.Equal(model, _registry.FindForDevice(card)?.DeviceNameMatch);

    [Theory]
    [InlineData("DDJ-1000", true)]
    [InlineData("ddj-1000 MIDI 1", true)]
    [InlineData("usb-Pioneer_DDJ-1000-00", true)]
    [InlineData("DDJ-1000SRT and DDJ-1000", true)]
    [InlineData("DDJ-1000SRT", false)]
    [InlineData("XDDJ-1000", false)]
    [InlineData("", false)]
    public void Only_a_whole_name_matches(string text, bool matches)
    {
        Assert.Equal(matches, _names.Matches(text, "DDJ-1000"));
        Assert.False(_names.Matches(text, ""));
    }
}
