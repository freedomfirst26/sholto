using Sholto.App.Audio.Timing;


namespace Sholto.App.Audio.Tests.Timing;

public class AudioCallbackStampTests
{
    [Fact]
    public void SequenceIsOddOnlyWhileACallbackIsInFlight()
    {
        var s = new AudioCallbackStamp();
        Assert.Equal(0, s.Sequence);
        s.Begin();
        Assert.Equal(1, s.Sequence & 1);
        s.End(1234);
        Assert.Equal(0, s.Sequence & 1);
        Assert.Equal(1234, s.Ticks);
        Assert.Equal(2, s.Sequence);
    }
}
