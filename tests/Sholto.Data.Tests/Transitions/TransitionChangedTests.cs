using Sholto.Data.Transitions;

namespace Sholto.Data.Tests;

public class TransitionChangedTests
{
    [Fact]
    public void Slot_is_zero()
    {
        var e = new TransitionChanged(TransitionStage.Armed, 0, 1, 16, 32, 0, 6, 0, true, TransitionRefusal.None);

        Assert.Equal(0, e.Slot);
    }
}
