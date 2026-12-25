using Sholto.Data.Logging;

namespace Sholto.Interface.Bench.Soak;

/// <summary>Counts the orders the native engine refused. The app's session only logs a refusal (a full queue, say), so the
/// log is where Bench can see one.</summary>
internal sealed class SoakOrderLog(ILog inner) : ILog
{
    private readonly ILog _inner = inner;
    private long _refused;

    public long Refused => Interlocked.Read(ref _refused);

    public void Write(LogLevel level, string message)
    {
        // NativeEngineSession.Check's words.
        if (message.StartsWith("native engine: ", StringComparison.Ordinal) && message.Contains(" failed (", StringComparison.Ordinal))
            Interlocked.Increment(ref _refused);
        _inner.Write(level, message);
    }
}
