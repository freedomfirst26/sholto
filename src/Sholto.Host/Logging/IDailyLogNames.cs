namespace Sholto.Host.Logging;

public interface IDailyLogNames
{
    string SearchPattern { get; }

    string Stamp(DateTime utc);

    string FileNameFor(string stampedLine);

    bool TryReadDate(string path, out DateOnly date);
}
