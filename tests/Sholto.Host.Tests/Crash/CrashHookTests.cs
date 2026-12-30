using Sholto.Host.Crash;


namespace Sholto.Host.Tests.Crash;

/// <summary>Each crash source reaches the writer once, and the hook never throws back into the runtime.</summary>
public sealed class CrashHookTests
{
    private readonly FakeSources _sources = new();
    private readonly RecordingWriter _writer = new();
    private readonly StringWriter _console = new();

    public CrashHookTests() => new CrashHook(_sources, _writer, _console).Install();

    [Fact]
    public void An_appdomain_exception_is_one_entry()
    {
        var e = new InvalidOperationException("domain");
        _sources.RaiseAppDomain(e);

        Assert.Equal([("AppDomain", (Exception)e)], _writer.Entries);
        Assert.Contains("/logs/crash-test.log", _console.ToString());
    }

    [Fact]
    public void An_unobserved_task_exception_is_one_entry()
    {
        var e = new AggregateException(new InvalidOperationException("task"));
        _sources.RaiseTask(e);

        Assert.Equal([("Background task", (Exception)e)], _writer.Entries);
    }

    [Fact]
    public void A_missing_app_menu_registrar_is_not_logged()
    {
        var e = new AggregateException(new InvalidOperationException(
            "org.freedesktop.DBus.Error.ServiceUnknown: The name com.canonical.AppMenu.Registrar was not provided by any .service files"));
        _sources.RaiseTask(e);

        Assert.Empty(_writer.Entries);
    }

    [Fact]
    public void A_ui_thread_exception_is_one_entry()
    {
        var e = new InvalidOperationException("ui");
        _sources.RaiseUi(e);

        Assert.Equal([("UI thread", (Exception)e)], _writer.Entries);
    }

    [Fact]
    public void A_ui_thread_exception_that_then_reaches_the_appdomain_is_logged_once()
    {
        var e = new InvalidOperationException("ui then domain");
        _sources.RaiseUi(e);
        _sources.RaiseAppDomain(e);

        Assert.Equal([("UI thread", (Exception)e)], _writer.Entries);
    }

    [Fact]
    public void A_writer_that_throws_does_not_throw_out_of_the_hook()
    {
        _writer.Fail = true;

        var thrown = Record.Exception(() => _sources.RaiseAppDomain(new InvalidOperationException("x")));

        Assert.Null(thrown);
        Assert.Contains("could not be written: disk full", _console.ToString());
    }

    private sealed class FakeSources : ICrashSources
    {
        public event Action<Exception>? AppDomainUnhandled;
        public event Action<Exception>? TaskUnobserved;
        public event Action<Exception>? UiThreadUnhandled;

        public void RaiseAppDomain(Exception e) => AppDomainUnhandled?.Invoke(e);
        public void RaiseTask(Exception e) => TaskUnobserved?.Invoke(e);
        public void RaiseUi(Exception e) => UiThreadUnhandled?.Invoke(e);
    }

    [Fact]
    public void Its_own_line_says_a_fatal_exception_was_written_but_not_for_a_background_task()
    {
        var hook = new CrashHook(_sources, _writer, TextWriter.Null);
        _sources.RaiseAppDomain(new InvalidOperationException("fatal"));
        var fatal = _console.ToString().TrimEnd();
        _console.GetStringBuilder().Clear();
        _sources.RaiseTask(new AggregateException(new InvalidOperationException("carried on")));

        Assert.True(hook.SaysFatalWasWritten(fatal));
        Assert.False(hook.SaysFatalWasWritten(_console.ToString().TrimEnd()));
    }

    private sealed class RecordingWriter : ICrashLogWriter
    {
        public List<(string, Exception)> Entries { get; } = [];
        public bool Fail { get; set; }

        public string Write(string source, Exception exception)
        {
            if (Fail)
                throw new IOException("disk full");
            Entries.Add((source, exception));
            return "/logs/crash-test.log";
        }

        public string Write(RecoveredCrash crash) => throw new NotSupportedException();
    }
}
