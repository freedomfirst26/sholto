using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests;

/// <summary>The FLX4 HEADPHONES MIX knob (B6 0C, 14-bit with its LSB on 2C) must reach both ends exactly: fully CUE is 0, fully
/// MASTER is 1, so the phones can carry one side alone.</summary>
public class DdjFlx4MappingHeadphoneMixTests
{
    private readonly DdjFlx4Options _options = new();
    private readonly DdjFlx4Mapping _mapping;

    public DdjFlx4MappingHeadphoneMixTests() => _mapping = new DdjFlx4Mapping(_options);

    private double Position(int value) =>
        Assert.IsType<ControllerEvent.HeadphoneMixMoved>(_mapping.Translate(new CcEvent(7, 0x0C, value))).Position;

    [Fact]
    public void Fully_CUE_is_exactly_zero() => Assert.Equal(0.0, Position(0));

    [Fact]
    public void Fully_MASTER_is_exactly_one() => Assert.Equal(1.0, Position(127));

    [Fact]
    public void The_turn_is_monotonic()
    {
        for (int v = 1; v <= 127; v++) Assert.True(Position(v) > Position(v - 1));
    }

    [Fact]
    public void The_LSB_is_not_read_as_a_position() => Assert.Null(_mapping.Translate(new CcEvent(7, 0x2C, 127)));

    [Fact]
    public void The_options_name_the_wire_numbers()
    {
        Assert.Equal(7, _options.HeadphoneMixChannel);
        Assert.Equal(0x0C, _options.HeadphoneMixControl);
    }
}
