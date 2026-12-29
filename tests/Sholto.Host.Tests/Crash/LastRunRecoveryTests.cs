using Microsoft.Extensions.Options;
using Sholto.Host.Crash;
using Sholto.Host.Logging;

namespace Sholto.Host.Tests.Crash;

/// <summary>What the last run printed as it died becomes one crash log entry, once, and a Sholto that is still running is
/// left alone.</summary>
public sealed class LastRunRecoveryTests : IDisposable
{
    private const string Running = "errors-20261223T220000000Z-41.log";
    private const string Closed = "errors-20261223T220000000Z-41.closed.log";
    private const string Header = RunErrorCapture.VersionPrefix + "1.5.0\n";
    private const string AccessViolation = "Fatal error.\nSystem.AccessViolationException: Attempted to read or write protected memory.\n   at Mixer.Render()\n";

    private readonly TempLogsFolder _logs = new();
    private readonly DateTime _ended = new(2026, 12, 23, 23, 30, 5, DateTimeKind.Utc);

    public void Dispose() => _logs.Dispose();

    private LastRun Recover()
    {
        var options = Options.Create(new ErrorCaptureOptions());
        var writer = new CrashLogWriter(_logs, new CrashAppVersion(null), TimeProvider.System);
        return new LastRunRecovery(_logs, new RunErrorFileNames(), new FatalErrorFinder(options), new RunLogTail(_logs, new DailyLogNames()),
            writer, new CrashHook(new SilentCrashSources(), writer, TextWriter.Null), options).Recover();
    }

    [Fact]
    public void A_fatal_error_becomes_an_entry_under_the_day_it_happened()
    {
        _logs.Write(Running, Header + "some chatter\n" + AccessViolation, _ended);
        _logs.Write("sholto-2026-12-23.log", "2026-12-23T23:30:04.000Z #41 [Magnet] snapped\n2026-12-23T23:30:04.500Z #42 [Magnet] someone else\n");

        var last = Recover();

        Assert.True(last.Crashed);
        Assert.Contains("Fatal error.", Assert.Single(last.Notes));
        Assert.Equal(["crash-2026-12-23.log", "sholto-2026-12-23.log"], _logs.Names());
        var entry = _logs.Read("crash-2026-12-23.log");
        Assert.Contains("=== Sholto crash ===", entry);
        Assert.Contains("Time (UTC): 2026-12-23T23:30:05.0000000Z", entry);
        Assert.Contains("Version: 1.5.0", entry);
        Assert.Contains("some chatter", entry);
        Assert.Contains("   at Mixer.Render()", entry);
        Assert.Contains("[Magnet] snapped", entry);
        Assert.DoesNotContain("someone else", entry);
    }

    [Fact]
    public void Each_run_is_dealt_with_once()
    {
        _logs.Write(Running, Header + AccessViolation, _ended);
        Recover();

        var second = Recover();

        Assert.False(second.Crashed);
        Assert.Empty(second.Notes);
        Assert.Equal(2, _logs.Read("crash-2026-12-23.log").Split("=== Sholto crash ===").Length);
    }

    [Fact]
    public void An_exception_the_hook_has_written_already_is_a_crash_without_a_second_entry()
    {
        _logs.Write(Running, Header + "Unhandled exception. System.InvalidOperationException: boom\n"
            + "Sholto crashed (AppDomain); crash log written to /logs/crash-2026-12-23.log\n", _ended);

        var last = Recover();

        Assert.True(last.Crashed);
        Assert.Empty(_logs.Names());
    }

    [Fact]
    public void A_background_exception_written_earlier_does_not_hide_the_fatal_one()
    {
        _logs.Write(Running, Header + "Sholto crashed (Background task); crash log written to /logs/crash-2026-12-23.log\n" + AccessViolation, _ended);

        Assert.True(Recover().Crashed);
        Assert.Contains("AccessViolationException", _logs.Read("crash-2026-12-23.log"));
    }

    [Fact]
    public void A_run_that_is_still_going_is_left_alone()
    {
        var path = _logs.Write(Running, Header + AccessViolation, _ended);
        using var held = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);

        var last = Recover();

        Assert.False(last.Crashed);
        Assert.Empty(last.Notes);
        Assert.Equal([Running], _logs.Names());
    }

    [Fact]
    public void A_run_that_was_killed_is_a_note_and_not_a_crash()
    {
        _logs.Write(Running, Header, _ended);

        var last = Recover();

        Assert.False(last.Crashed);
        Assert.Contains("2026-12-23 22:00:00Z did not close normally", Assert.Single(last.Notes));
        Assert.Empty(_logs.Names());
    }

    [Fact]
    public void A_run_that_closed_normally_leaves_nothing()
    {
        _logs.Write(Closed, Header + "chatter\n", _ended);

        var last = Recover();

        Assert.False(last.Crashed);
        Assert.Empty(last.Notes);
        Assert.Empty(_logs.Names());
    }

    [Fact]
    public void A_crash_while_closing_is_still_kept()
    {
        _logs.Write(Closed, Header + AccessViolation, _ended);

        Assert.True(Recover().Crashed);
        Assert.Contains("while closing", _logs.Read("crash-2026-12-23.log"));
    }

    [Fact]
    public void No_logs_folder_is_no_last_run()
    {
        _logs.Dispose();

        Assert.False(Recover().Crashed);
    }
}
