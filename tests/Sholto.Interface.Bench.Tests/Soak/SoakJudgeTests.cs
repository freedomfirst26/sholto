using Microsoft.Extensions.Options;
using Sholto.Interface.Bench.Soak;

namespace Sholto.Interface.Bench.Tests.Soak;

public sealed class SoakJudgeTests
{
    private readonly SoakJudge _judge = new(Options.Create(new SoakOptions()));

    private static SoakReading Reading(double gapMs, long callbacks = 1000, long faults = 0, long dropped = 0) =>
        new(TimeSpan.FromSeconds(1), new SoakCounters(callbacks, 0, gapMs, faults, dropped), 0, 0, null);

    [Fact]
    public void AGapWithinTwiceTheControls_Passes() =>
        Assert.Empty(_judge.Failures(Reading(3), Reading(6), limitGaps: true));

    [Fact]
    public void ALongerGap_FailsOnlyWhereGapsAreLimited()
    {
        Assert.Single(_judge.Failures(Reading(3), Reading(6.1), limitGaps: true));
        Assert.Empty(_judge.Failures(Reading(3), Reading(6.1), limitGaps: false));
    }

    [Fact]
    public void FaultsDroppedOrdersAndASilentLoop_FailEitherRun()
    {
        Assert.Single(_judge.Failures(Reading(3, faults: 1), Reading(3), limitGaps: false));
        Assert.Single(_judge.Failures(Reading(3), Reading(3, dropped: 2), limitGaps: false));
        Assert.Single(_judge.Failures(Reading(3), Reading(0, callbacks: 0), limitGaps: false));
    }
}
