using Sholto.Data.Logging;

namespace Sholto.Host.Logging;

/// <summary>The app's log factory: every tagged log it makes writes to the console log factory's log for that tag
/// and to the one line sink (the daily log file). Built once, at the composition root.</summary>
public sealed class TeeLogFactory(ILogFactory console, ILogLineSink sink) : ITeeLogFactory
{
    private readonly ILogFactory _console = console;
    private readonly ILogLineSink _sink = sink;

    public ILog Create(string tag) => new TeeLog(_console.Create(tag), _sink, tag);
}
