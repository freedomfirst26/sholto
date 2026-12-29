using Sholto.Data.Transitions;

namespace Sholto.Data.Tests.Transitions;

public class TransitionSettingsChangedTests
{
    [Fact]
    public void Slot_is_zero() => Assert.Equal(0, new TransitionSettingsChanged().Slot);
}
