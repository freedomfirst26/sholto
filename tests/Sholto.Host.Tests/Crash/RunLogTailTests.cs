using Sholto.Host.Crash;
using Sholto.Host.Logging;

namespace Sholto.Host.Tests.Crash;

/// <summary>Only the crashed run's own lines are taken from a daily log that other runs write to as well.</summary>
public sealed class RunLogTailTests : IDisposable
{
    private readonly TempLogsFolder _logs = new();
    private readonly RunErrorFile _run = new(new DateTime(2026, 12, 24, 23, 0, 0, DateTimeKind.Utc), 41, ClosedNormally: false);

    public void Dispose() => _logs.Dispose();

    private IReadOnlyList<string> Read(DateTime endedUtc, int count) =>
        new RunLogTail(_logs, new DailyLogNames()).Read(_run, endedUtc, count);

    [Fact]
    public void Another_instance_and_an_earlier_run_with_the_same_number_are_left_out()
    {
        _logs.Write("sholto-2026-12-24.log", """
            2026-12-24T09:00:00.000Z #41 [A] an earlier run
            2026-12-24T23:00:01.000Z #41 [A] ours
              more of ours
            2026-12-24T23:00:02.000Z #410 [A] another instance
              more of the other
            2026-12-24T23:00:03.000Z #41 [A] ours again

            """);

        Assert.Equal(["2026-12-24T23:00:01.000Z #41 [A] ours", "  more of ours", "2026-12-24T23:00:03.000Z #41 [A] ours again"],
            Read(new DateTime(2026, 12, 24, 23, 1, 0, DateTimeKind.Utc), 10));
    }

    [Fact]
    public void A_run_past_midnight_is_read_from_both_days_and_cut_to_the_last_lines()
    {
        _logs.Write("sholto-2026-12-24.log", "2026-12-24T23:59:58.000Z #41 a\n2026-12-24T23:59:59.000Z #41 b\n");
        _logs.Write("sholto-2026-12-25.log", "2026-12-25T00:00:01.000Z #41 c\n");

        Assert.Equal(["2026-12-24T23:59:59.000Z #41 b", "2026-12-25T00:00:01.000Z #41 c"],
            Read(new DateTime(2026, 12, 25, 0, 0, 2, DateTimeKind.Utc), 2));
    }

    [Fact]
    public void No_log_is_no_lines() => Assert.Empty(Read(new DateTime(2026, 12, 24, 23, 1, 0, DateTimeKind.Utc), 10));
}
