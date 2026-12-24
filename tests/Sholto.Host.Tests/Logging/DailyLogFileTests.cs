using Microsoft.Extensions.Options;
using Sholto.Data.Logging;
using Sholto.Host.Crash;
using Sholto.Host.Logging;

namespace Sholto.Host.Tests.Logging;

/// <summary>The app's log lines also land, UTC-stamped, in sholto-&lt;UTC date&gt;.log in the logs folder, and
/// daily files older than the retention window are deleted.</summary>
public sealed class DailyLogFileTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "sholto-logs-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public void Lines_logged_through_the_app_log_factory_reach_the_console_and_todays_file_with_a_utc_stamp()
    {
        var logs = Path.Combine(_root, "sholto", "logs");
        var console = new StringWriter();
        var time = new FixedTime(new DateTimeOffset(2026, 12, 20, 22, 15, 30, 250, TimeSpan.FromHours(-3)));
        var file = new DailyLogFile(new CrashLogLocator(logs), time, new DailyLogNames(), 41);
        var factory = new TeeLogFactory(new ConsoleLogFactory(console), file);

        factory.Create("Dropout").Info("late callback 12.3 ms");
        factory.Create("Magnet").Info("snapped to bar 17");
        factory.Create("").Info("untagged");
        file.Dispose();

        var path = Path.Combine(logs, "sholto-2026-12-21.log");
        Assert.Equal(
        [
            "2026-12-21T01:15:30.250Z #41 [Dropout] late callback 12.3 ms",
            "2026-12-21T01:15:30.250Z #41 [Magnet] snapped to bar 17",
            "2026-12-21T01:15:30.250Z #41 untagged",
        ], File.ReadAllLines(path));
        Assert.Equal(
            ["[Dropout] late callback 12.3 ms", "[Magnet] snapped to bar 17", "untagged"],
            console.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void A_later_session_the_same_day_appends_and_the_next_utc_day_starts_a_new_file()
    {
        var day1 = new DailyLogFile(new CrashLogLocator(_root), new FixedTime(new DateTimeOffset(2026, 12, 20, 9, 0, 0, TimeSpan.Zero)), new DailyLogNames(), 41);
        day1.Append("[A] first");
        day1.Dispose();
        var again = new DailyLogFile(new CrashLogLocator(_root), new FixedTime(new DateTimeOffset(2026, 12, 20, 23, 0, 0, TimeSpan.Zero)), new DailyLogNames(), 41);
        again.Append("[A] second");
        again.Dispose();
        var day2 = new DailyLogFile(new CrashLogLocator(_root), new FixedTime(new DateTimeOffset(2026, 12, 21, 0, 0, 1, TimeSpan.Zero)), new DailyLogNames(), 41);
        day2.Append("[A] third");
        day2.Dispose();

        Assert.Equal(2, File.ReadAllLines(Path.Combine(_root, "sholto-2026-12-20.log")).Length);
        Assert.Single(File.ReadAllLines(Path.Combine(_root, "sholto-2026-12-21.log")));
    }

    [Fact]
    public void Retention_deletes_a_15_day_old_daily_log_and_keeps_the_last_14_days_and_crash_logs()
    {
        Directory.CreateDirectory(_root);
        string[] names =
        [
            "sholto-2026-12-05.log", // 15 days old: deleted
            "sholto-2026-12-07.log", // 13 days old: the oldest of the 14 days kept
            "sholto-2026-12-20.log", // today
            "crash-2026-11-01.log",  // crash logs are not ours to prune
            "sholto-notes.log",      // not a dated daily log
        ];
        foreach (var name in names)
            File.WriteAllText(Path.Combine(_root, name), "x");
        var retention = new LogFileRetention(new CrashLogLocator(_root),
            new FixedTime(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero)), new DailyLogNames(), Options.Create(new LogFileOptions()));

        retention.Prune();

        Assert.Equal(
            ["crash-2026-11-01.log", "sholto-2026-12-07.log", "sholto-2026-12-20.log", "sholto-notes.log"],
            Directory.GetFiles(_root).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Retention_of_a_missing_folder_does_nothing()
    {
        new LogFileRetention(new CrashLogLocator(Path.Combine(_root, "absent")), TimeProvider.System,
            new DailyLogNames(), Options.Create(new LogFileOptions())).Prune();

        Assert.False(Directory.Exists(_root));
    }

    [Fact]
    public void The_log_file_defaults_keep_14_days()
    {
        Assert.Equal(14, new LogFileOptions().RetentionDays);
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        private readonly DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now.ToUniversalTime();
    }
}
