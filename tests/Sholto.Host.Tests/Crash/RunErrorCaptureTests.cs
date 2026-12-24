using Microsoft.Extensions.Options;
using Sholto.Host.Crash;
using Sholto.Host.Logging;

namespace Sholto.Host.Tests.Crash;

/// <summary>The capture makes one locked file per run, renames it on a normal close, and gives up quietly when it cannot
/// work.</summary>
public sealed class RunErrorCaptureTests : IDisposable
{
    private const string Terminal = "/dev/pts/3";

    private readonly TempLogsFolder _logs = new();

    public void Dispose() => _logs.Dispose();

    private RunErrorCapture Capture(IStandardErrorRedirect redirect, IErrorOutputMirror mirror, ICrashLogLocator? folder = null) =>
        new(folder ?? _logs, new RunErrorFileNames(), redirect, mirror, new CrashAppVersion(null), TimeProvider.System, 41);

    [Fact]
    public void The_error_output_goes_to_a_file_of_this_run_that_says_the_version()
    {
        var redirect = new FakeErrorRedirect(Terminal);

        Assert.True(Capture(redirect, new RecordingErrorMirror()).Start());

        var name = Assert.Single(_logs.Names());
        Assert.EndsWith("-41.log", name);
        Assert.Equal(Path.Combine(_logs.LogsFolder, name), redirect.Path);
        using var reader = new StreamReader(new FileStream(redirect.Path!, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
        Assert.Equal(RunErrorCapture.VersionPrefix + "unknown\n", reader.ReadToEnd());
    }

    [Fact]
    public void Another_instance_starting_meanwhile_does_not_take_it()
    {
        var capture = Capture(new FakeErrorRedirect(Terminal), new RecordingErrorMirror());
        capture.Start();
        var options = Options.Create(new ErrorCaptureOptions());
        var writer = new CrashLogWriter(_logs, new CrashAppVersion(null), TimeProvider.System);

        var last = new LastRunRecovery(_logs, new RunErrorFileNames(), new FatalErrorFinder(options), new RunLogTail(_logs, new DailyLogNames()),
            writer, new CrashHook(new SilentCrashSources(), writer, TextWriter.Null), options).Recover();

        Assert.Empty(last.Notes);
        Assert.Single(_logs.Names());
        capture.MarkClosedNormally();
    }

    [Fact]
    public void A_normal_close_shows_in_the_name()
    {
        var capture = Capture(new FakeErrorRedirect(Terminal), new RecordingErrorMirror());
        capture.Start();

        capture.MarkClosedNormally();

        Assert.EndsWith("-41.closed.log", Assert.Single(_logs.Names()));
    }

    [Theory]
    [InlineData(Terminal, 1)]
    [InlineData("pipe:[99]", 1)]
    [InlineData("/home/dj/errors.txt", 1)]
    [InlineData("socket:[99]", 0)]
    [InlineData("/dev/null", 0)]
    [InlineData(null, 0)]
    public void The_output_is_mirrored_only_where_somebody_reads_it(string? target, int mirrors)
    {
        var mirror = new RecordingErrorMirror();

        Capture(new FakeErrorRedirect(target), mirror).Start();

        Assert.Equal(mirrors, mirror.Started);
    }

    [Fact]
    public void A_mirror_that_fails_does_not_stop_the_capture() =>
        Assert.True(Capture(new FakeErrorRedirect(Terminal), new RecordingErrorMirror(fails: true)).Start());

    [Fact]
    public void A_redirect_that_fails_leaves_nothing_behind()
    {
        var capture = Capture(new FakeErrorRedirect(Terminal, works: false), new RecordingErrorMirror());

        Assert.False(capture.Start());
        capture.MarkClosedNormally();

        Assert.Empty(_logs.Names());
    }

    [Fact]
    public void A_logs_folder_that_cannot_be_made_is_no_reason_to_fail()
    {
        var file = _logs.Write("in-the-way", "");

        Assert.False(Capture(new FakeErrorRedirect(Terminal), new RecordingErrorMirror(), new CrashLogLocator(Path.Combine(file, "logs"))).Start());
    }
}
