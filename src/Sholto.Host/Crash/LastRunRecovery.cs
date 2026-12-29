using Microsoft.Extensions.Options;

namespace Sholto.Host.Crash;

/// <summary>On start, goes through the error output files of runs that are over and turns any fatal error in them into a
/// crash log entry, then deletes them, so each run is dealt with once. A file another running Sholto holds is locked and
/// left alone. Never throws.</summary>
public sealed class LastRunRecovery(ICrashLogLocator logsFolder, IRunErrorFileNames names, IFatalErrorFinder finder,
    IRunLogTail log, ICrashLogWriter writer, CrashHook hook, IOptions<ErrorCaptureOptions> options)
{
    private const string ManagedException = "Unhandled exception";
    private const string Unknown = "unknown";

    private readonly string _folder = logsFolder.LogsFolder;
    private readonly IRunErrorFileNames _names = names;
    private readonly IFatalErrorFinder _finder = finder;
    private readonly IRunLogTail _log = log;
    private readonly ICrashLogWriter _writer = writer;
    private readonly CrashHook _hook = hook;
    private readonly int _logLines = options.Value.LogLines;

    public LastRun Recover()
    {
        var crashed = false;
        var unclean = false;
        var notes = new List<string>();
        foreach (var path in Files())
        {
            try
            {
                if (!_names.TryRead(path, out var run))
                    continue;
                crashed |= Recover(path, run, notes);
                // With or without error text: a crash inside a system library leaves none.
                unclean |= !run.ClosedNormally;
            }
            catch (IOException) { /* in use by a Sholto that is still running, or gone since we listed it */ }
            catch (Exception e) { notes.Add($"could not read {Path.GetFileName(path)}: {e.Message}"); }
        }
        return new LastRun(crashed, notes, unclean);
    }

    private IReadOnlyList<string> Files()
    {
        try
        {
            return Directory.Exists(_folder)
                ? [.. Directory.EnumerateFiles(_folder, _names.SearchPattern).Order(StringComparer.Ordinal)]
                : [];
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return []; }
    }

    private bool Recover(string path, RunErrorFile run, List<string> notes)
    {
        // The exclusive lock fails while the run lives, and makes two starts at the same moment take turns.
        using var file = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        // The other start may have dealt with it, and deleted it, between our open and our lock.
        if (!File.Exists(path))
            return false;
        var ended = File.GetLastWriteTimeUtc(path);
        using var reader = new StreamReader(file);
        var version = Version(reader.ReadLine());
        var hookWroteIt = false;
        var error = _finder.Find(Lines(reader, line => hookWroteIt |= _hook.SaysFatalWasWritten(line)));
        // An exception nobody caught is in the crash log already, written by the hook as it happened.
        var alreadyWritten = hookWroteIt && error?.Headline.StartsWith(ManagedException, StringComparison.Ordinal) == true;
        if (error is not null && !alreadyWritten)
        {
            var source = run.ClosedNormally ? "error output, while closing" : "error output of a run that stopped by itself";
            var crashLog = _writer.Write(new RecoveredCrash(ended, version, source, error, _log.Read(run, ended, _logLines)));
            notes.Add($"an earlier run crashed ({error.Headline}); the crash log is {crashLog}");
        }
        else if (error is not null)
        {
            notes.Add($"an earlier run crashed ({error.Headline})");
        }
        else if (!run.ClosedNormally)
        {
            notes.Add($"the run that started {run.StartedUtc:yyyy-MM-dd HH:mm:ss}Z did not close normally and left no error text (closed from outside, the computer went off, or a crash inside a system library)");
        }
        // Deleted while still locked, so no other start can take it up again.
        File.Delete(path);
        return error is not null;
    }

    private string Version(string? header) =>
        header is not null && header.StartsWith(RunErrorCapture.VersionPrefix, StringComparison.Ordinal)
            ? header[RunErrorCapture.VersionPrefix.Length..]
            : Unknown;

    private IEnumerable<string> Lines(StreamReader reader, Action<string> seen)
    {
        while (reader.ReadLine() is { } line)
        {
            seen(line);
            yield return line;
        }
    }
}
