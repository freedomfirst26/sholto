using System.Text;

namespace Sholto.Host.Crash;

/// <summary>Keeps everything this run writes to its error output in a file of its own in the logs folder. That is where
/// the runtime prints a fatal error (an access violation, a stack overflow) before it aborts, which no handler of ours
/// ever sees. <see cref="LastRunRecovery"/> reads the file on the next start.
/// <para>The file stays locked (shared) for the life of the process, so another Sholto running at the same time can tell
/// it is in use. It is locked under a temporary name first, so there is no moment when it looks abandoned.</para>
/// <para>Best effort: whatever goes wrong here, the app starts as it would without it.</para></summary>
public sealed class RunErrorCapture(ICrashLogLocator logsFolder, IRunErrorFileNames names, IStandardErrorRedirect redirect,
    IErrorOutputMirror mirror, ICrashAppVersion version, TimeProvider time, int processId)
{
    private const string NoOutput = "/dev/null";
    private const string SocketPrefix = "socket:";

    private readonly string _folder = logsFolder.LogsFolder;
    private readonly IRunErrorFileNames _names = names;
    private readonly IStandardErrorRedirect _redirect = redirect;
    private readonly IErrorOutputMirror _mirror = mirror;
    private readonly ICrashAppVersion _version = version;
    private readonly TimeProvider _time = time;
    private readonly int _processId = processId;
    private RunErrorFile _run;
    private FileStream? _file;

    /// <summary>The first line of every run's file; <see cref="LastRunRecovery"/> reads the version from it.</summary>
    public const string VersionPrefix = "Error output of Sholto ";

    /// <summary>Starts the capture. False when it could not: the error output is then left as it was.</summary>
    public bool Start()
    {
        try
        {
            _run = new RunErrorFile(_time.GetUtcNow().UtcDateTime, _processId, ClosedNormally: false);
            Directory.CreateDirectory(_folder);
            var pending = Path.Combine(_folder, _names.PendingNameOf(_run));
            // FileShare.Read is a shared lock: readers (a problem report) get in, LastRunRecovery's exclusive one does not.
            _file = new FileStream(pending, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Read);
            var header = Encoding.UTF8.GetBytes(VersionPrefix + _version.Version + "\n");
            _file.Write(header);
            _file.Flush();
            var path = Path.Combine(_folder, _names.NameOf(_run));
            File.Move(pending, path);
            MirrorIfWatched(path, header.Length);
            if (_redirect.AppendTo(path))
                return true;
            Abandon(path);
        }
        catch (Exception)
        {
            Abandon(null);
        }
        return false;
    }

    /// <summary>The app is closing as it should. The file keeps receiving output under its new name, so a crash during
    /// the last moments is still kept.</summary>
    public void MarkClosedNormally()
    {
        if (_file is null)
            return;
        try
        {
            File.Move(Path.Combine(_folder, _names.NameOf(_run)),
                Path.Combine(_folder, _names.NameOf(_run with { ClosedNormally = true })));
        }
        catch (Exception)
        {
            // The next start then reports a run that did not close normally; nothing else depends on it.
        }
    }

    // The app menu gives a socket (the system journal) or nothing at all: nobody is watching, so no mirror is needed.
    private void MirrorIfWatched(string path, long skipBytes)
    {
        var target = _redirect.CurrentTarget();
        if (target is null or NoOutput || target.StartsWith(SocketPrefix, StringComparison.Ordinal))
            return;
        try { _mirror.Start(path, skipBytes); }
        catch (Exception)
        {
            // No shell or no tail: the terminal loses its copy, the file does not.
        }
    }

    private void Abandon(string? path)
    {
        try
        {
            if (path is not null)
                File.Delete(path);
            _file?.Dispose();
        }
        catch (Exception)
        {
            // Left behind: the next start clears it.
        }
        _file = null;
    }
}
