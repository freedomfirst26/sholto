using Sholto.App.Audio.TimeStretch;

namespace Sholto.App.Audio.Tests.TimeStretch;

public class KeyLockOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var options = new KeyLockOptions();
        Assert.Equal(1536, options.WindowFrames);
        Assert.Equal(256, options.SearchFrames);
        Assert.Equal(4, options.CorrelationDecimation);
        Assert.Equal(0.5, options.MinSpeed);
        Assert.Equal(2.0, options.MaxSpeed);
        Assert.True(options.OnByDefault);
    }
}
