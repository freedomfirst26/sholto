using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests;

/// <summary>The FLX4 tempo fader's centre detent (MSB 64) must land on exactly 0.5, the 1.0x point, so a deck at
/// the centre click plays at the track's own speed. The ends stay at 0 and 1 and the map stays monotonic.</summary>
public class DdjFlx4MappingTempoCentreTests
{
    private readonly DdjFlx4Options _options = new();
    private readonly DdjFlx4Mapping _mapping;

    public DdjFlx4MappingTempoCentreTests() => _mapping = new DdjFlx4Mapping(_options);

    private double Position(int value, int channel)
    {
        var e = _mapping.Translate(new CcEvent(channel, _options.TempoControl, value));
        var tempo = Assert.IsType<ControllerEvent.TempoMoved>(e);
        return tempo.Position;
    }

    [Fact]
    public void Centre_detent_is_exactly_half() => Assert.Equal(0.5, Position(64, _options.Deck0Channel));

    [Fact]
    public void Centre_detent_is_exactly_half_on_deck_2() => Assert.Equal(0.5, Position(64, _options.Deck1Channel));

    [Fact]
    public void Top_is_zero() => Assert.Equal(0.0, Position(0, _options.Deck0Channel));

    [Fact]
    public void Bottom_is_one() => Assert.Equal(1.0, Position(127, _options.Deck0Channel));

    [Fact]
    public void Positions_strictly_increase()
    {
        double previous = -1;
        for (int v = 0; v <= 127; v++)
        {
            double p = Position(v, _options.Deck0Channel);
            Assert.True(p > previous, $"value {v}: {p} is not above {previous}");
            previous = p;
        }
    }
}
