using Sholto.App.Audio.Decks;

namespace Sholto.App.Audio.Tests.Decks;

public class LoopOptionsTests
{
    [Fact]
    public void Defaults_are_beat_snap_and_a_256_frame_fade()
    {
        var options = new LoopOptions();
        Assert.Equal("beat-snap", options.Mode);
        Assert.Equal(256, options.FadeMs * 48, 6);
    }

    [Fact]
    public void Halving_stops_at_a_thirty_second_of_a_beat_or_ten_milliseconds_without_a_tempo()
    {
        var options = new LoopOptions();
        Assert.Equal(1 / 32.0, options.MinBeats);
        Assert.Equal(0.010, options.MinLengthSec);
    }
}
