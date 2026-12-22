using Sholto.Data.Logging;

namespace Sholto.Host.Logging;

/// <summary>One tagged log written twice: to the console log as before, and as the same <c>[tag] message</c> line
/// to the line sink (the daily log file).</summary>
public sealed class TeeLog(ILog console, ILogLineSink sink, string tag) : ILog
{
    private readonly ILog _console = console;
    private readonly ILogLineSink _sink = sink;
    private readonly string _prefix = tag.Length == 0 ? "" : $"[{tag}] ";

    public void Write(LogLevel level, string message)
    {
        _console.Write(level, message);
        _sink.Append(_prefix + message);
    }
}
