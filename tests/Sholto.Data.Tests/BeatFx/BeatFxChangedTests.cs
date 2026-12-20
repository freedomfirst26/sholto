using Sholto.Data.BeatFx;
using Xunit;

namespace Sholto.Data.Tests.BeatFx;

public class BeatFxChangedTests
{
    [Fact]
    public void Slot_is_zero_because_the_unit_is_a_singleton()
    {
        var e = new BeatFxChanged("echo", "Echo", 0, 4, 0.5, 0.5, false, BeatFxChannel.Both);
        Assert.Equal(0, e.Slot);
    }
}
