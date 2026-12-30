namespace Sholto.Host.Crash;

/// <summary>Routes every unhandled exception from <see cref="ICrashSources"/> to the crash log writer and says on
/// <c>stderr</c> where it went. It never throws out of a handler and never marks an exception handled, so the
/// process exits (or not) exactly as it would without the hook. A UI-thread exception left unhandled reaches the
/// AppDomain handler too; the second sighting of the same exception object is not logged again.</summary>
public sealed class CrashHook(ICrashSources sources, ICrashLogWriter writer, TextWriter console)
{
    private const string AppDomainSource = "AppDomain";
    private const string UiThreadSource = "UI thread";
    private const string AppMenuRegistrar = "com.canonical.AppMenu.Registrar";

    private readonly ICrashSources _sources = sources;
    private readonly ICrashLogWriter _writer = writer;
    private readonly TextWriter _console = console;
    private Exception? _lastLogged;

    public void Install()
    {
        _sources.AppDomainUnhandled += e => Log(AppDomainSource, e);
        _sources.TaskUnobserved += e =>
        {
            if (!IsMissingAppMenuRegistrar(e))
                Log("Background task", e);
        };
        _sources.UiThreadUnhandled += e => Log(UiThreadSource, e);
    }

    /// <summary>True when <paramref name="line"/> is what the hook prints after it wrote the entry for an exception that
    /// ends the process. (An unobserved task exception is written too, but the app carries on.)</summary>
    public bool SaysFatalWasWritten(string line) =>
        line.StartsWith(WrittenLine(AppDomainSource), StringComparison.Ordinal)
        || line.StartsWith(WrittenLine(UiThreadSource), StringComparison.Ordinal);

    private string WrittenLine(string source) => $"Sholto crashed ({source}); crash log written to ";

    /// <summary>The desktop's AppMenu service is absent on many Linux sessions; Avalonia's failed attempt to register
    /// surfaces as an unobserved task exception, but nothing is wrong and it happens on every start.</summary>
    private static bool IsMissingAppMenuRegistrar(Exception exception)
    {
        if (exception is AggregateException aggregate)
        {
            foreach (var inner in aggregate.InnerExceptions)
            {
                if (IsMissingAppMenuRegistrar(inner))
                    return true;
            }
            return false;
        }
        return exception.Message.Contains(AppMenuRegistrar, StringComparison.Ordinal)
            || (exception.InnerException is { } nested && IsMissingAppMenuRegistrar(nested));
    }

    private void Log(string source, Exception exception)
    {
        try
        {
            if (ReferenceEquals(Interlocked.Exchange(ref _lastLogged, exception), exception))
                return;
            var path = _writer.Write(source, exception);
            _console.WriteLine(WrittenLine(source) + path);
        }
        catch (Exception failure)
        {
            // A crash handler must not throw: the best left to do is say so, and that may fail too.
            try { _console.WriteLine($"Sholto crashed ({source}) and the crash log could not be written: {failure.Message}"); }
            catch { /* nothing left to report to */ }
        }
    }
}
