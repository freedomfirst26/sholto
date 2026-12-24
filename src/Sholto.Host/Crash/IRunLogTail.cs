namespace Sholto.Host.Crash;

/// <summary>The last lines one run wrote to the daily log.</summary>
public interface IRunLogTail
{
    /// <summary>Up to <paramref name="count"/> lines, oldest first, of the run <paramref name="run"/> that ended at
    /// <paramref name="endedUtc"/>. Empty when none can be read.</summary>
    IReadOnlyList<string> Read(RunErrorFile run, DateTime endedUtc, int count);
}
