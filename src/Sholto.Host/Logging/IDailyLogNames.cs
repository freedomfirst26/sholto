namespace Sholto.Host.Logging;

public interface IDailyLogNames
{
    string SearchPattern { get; }

    string Stamp(DateTime utc);

    /// <summary>What a log line carries after its time to say which running Sholto wrote it.</summary>
    string ProcessMark(int processId);

    /// <summary>True when <paramref name="line"/> starts with a time, so it begins a message.</summary>
    bool IsStamped(string line);

    string FileNameFor(string stampedLine);

    bool TryReadDate(string path, out DateOnly date);
}
