using System.Runtime;
using Sholto.App.Memory;

namespace Sholto.App.Tests.Memory;

public class GcLatencyPolicyTests
{
    [Fact]
    public void Playing_uses_sustained_low_latency_and_stopping_restores_the_mode_before()
    {
        var before = GCSettings.LatencyMode;
        var policy = new GcLatencyPolicy();
        try
        {
            policy.EnterPlaying();
            Assert.Equal(GCLatencyMode.SustainedLowLatency, GCSettings.LatencyMode);
            policy.EnterPlaying(); // a second enter does not forget the mode to restore
        }
        finally
        {
            policy.LeavePlaying();
        }

        Assert.Equal(before, GCSettings.LatencyMode);
    }
}
