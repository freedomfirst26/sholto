using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests;

/// <summary>The FLX4's EQ knobs and TRIM knob click into a centre detent (MSB 64). It must land on exactly 0.5, the
/// flat / unity point, so an untouched deck's EQ and trim are bypassed bit-exact rather than sitting a fraction of
/// a dB off. The ends stay at 0 and 1 and the map stays monotonic, as the tempo fader's does.</summary>
public class DdjFlx4MappingEqTrimCentreTests
{
    private readonly DdjFlx4Options _options = new();
    private readonly DdjFlx4Mapping _mapping;

    public DdjFlx4MappingEqTrimCentreTests() => _mapping = new DdjFlx4Mapping(_options);

    public static TheoryData<string, int> Controls()
    {
        var options = new DdjFlx4Options();
        var data = new TheoryData<string, int>();
        foreach (var channel in new[] { options.Deck0Channel, options.Deck1Channel })
        {
            data.Add("high", channel);
            data.Add("mid", channel);
            data.Add("low", channel);
            data.Add("trim", channel);
        }
        return data;
    }

    private double Value(string control, int channel, int value)
    {
        int cc = control switch
        {
            "high" => _options.EqHighControl,
            "mid" => _options.EqMidControl,
            "low" => _options.EqLowControl,
            _ => _options.TrimControl,
        };
        return _mapping.Translate(new CcEvent(channel, cc, value)) switch
        {
            ControllerEvent.EqMoved eq => eq.Value,
            ControllerEvent.TrimMoved trim => trim.Value,
            var other => throw new Xunit.Sdk.XunitException($"{control} gave {other}"),
        };
    }

    [Theory]
    [MemberData(nameof(Controls))]
    public void Centre_detent_is_exactly_half(string control, int channel) =>
        Assert.Equal(0.5, Value(control, channel, 64));

    [Theory]
    [MemberData(nameof(Controls))]
    public void The_ends_are_zero_and_one(string control, int channel)
    {
        Assert.Equal(0.0, Value(control, channel, 0));
        Assert.Equal(1.0, Value(control, channel, 127));
    }

    [Theory]
    [MemberData(nameof(Controls))]
    public void Values_strictly_increase(string control, int channel)
    {
        double previous = -1;
        for (int v = 0; v <= 127; v++)
        {
            double p = Value(control, channel, v);
            Assert.True(p > previous, $"value {v}: {p} is not above {previous}");
            previous = p;
        }
    }
}
