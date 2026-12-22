using Sholto.App.Audio.Output;

namespace Sholto.App.Audio.Tests.Output;

public class AudioOutputOptionsTests
{
    [Fact]
    public void Defaults_are_todays_device_buffer()
    {
        var options = new AudioOutputOptions();
        Assert.Equal(20, options.PeriodMs);
        Assert.Equal(3, options.Periods);
    }
}
