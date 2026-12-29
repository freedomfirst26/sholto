using Sholto.Host.Logging;

namespace Sholto.Host.Crash;

/// <summary>See <see cref="IRunLogTail"/>. Two instances write to the same daily log, so a run's lines are told apart by
/// the process number each line carries, and by time, since process numbers are used again.</summary>
public sealed class RunLogTail(ICrashLogLocator logsFolder, IDailyLogNames names) : IRunLogTail
{
    private readonly string _folder = logsFolder.LogsFolder;
    private readonly IDailyLogNames _names = names;

    public IReadOnlyList<string> Read(RunErrorFile run, DateTime endedUtc, int count)
    {
        var last = new Queue<string>();
        try
        {
            // The last day it ran, and the one before for a run that ended just after midnight.
            var from = endedUtc.AddDays(-1) > run.StartedUtc ? endedUtc.AddDays(-1) : run.StartedUtc;
            foreach (var day in new[] { from, endedUtc }.Select(at => _names.FileNameFor(_names.Stamp(at))).Distinct())
                ReadDay(Path.Combine(_folder, day), run, last, count);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // What was read so far is still worth having.
        }
        return [.. last];
    }

    private void ReadDay(string path, RunErrorFile run, Queue<string> last, int count)
    {
        if (!File.Exists(path))
            return;
        var started = _names.Stamp(run.StartedUtc);
        var mark = " " + _names.ProcessMark(run.ProcessId) + " ";
        using var reader = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        var ours = false;
        while (reader.ReadLine() is { } line)
        {
            // A line with no time of its own continues the message above it.
            if (line.Length > started.Length && _names.IsStamped(line))
                ours = string.CompareOrdinal(line, 0, started, 0, started.Length) >= 0
                    && string.CompareOrdinal(line, started.Length, mark, 0, mark.Length) == 0;
            if (!ours)
                continue;
            last.Enqueue(line);
            if (last.Count > count)
                last.Dequeue();
        }
    }
}
