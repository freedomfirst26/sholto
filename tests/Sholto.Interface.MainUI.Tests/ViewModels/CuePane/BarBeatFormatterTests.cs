using Sholto.Interface.MainUI.ViewModels.CuePane;

namespace Sholto.Interface.MainUI.Tests.ViewModels.CuePane;

public class BarBeatFormatterTests
{
    private readonly BarBeatFormatter _positions = new();

    // First downbeat at 0.5 s, 120 BPM.
    [Theory]
    [InlineData(0.5, "1.1")]
    [InlineData(2.0, "1.4")]
    [InlineData(2.5, "2.1")]
    [InlineData(2.4999999, "2.1")]   // a hair under a beat counts as on it
    [InlineData(0.0, "0.4")]         // before the first downbeat: the last beat of bar 0
    public void Bars_and_beats_count_from_one(double sec, string expected) => Assert.Equal(expected, _positions.Format(sec, 0.5, 2.0));

    [Fact]
    public void Without_a_grid_it_is_a_time() => Assert.Equal("1:15", _positions.Format(75.4, 0, 0));
}
