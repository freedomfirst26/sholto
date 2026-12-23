using Sholto.Data.Timing;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>An app thread that runs posted work at once on the caller, and is <see cref="IsCurrent"/> only while that
/// work runs, so a test can tell what an import does on the app thread from what it does off it.</summary>
internal sealed class InlineAppThread : IAppThread
{
    private readonly ThreadLocal<bool> _running = new();

    public bool IsCurrent => _running.Value;

    public void Post(Action action)
    {
        var outer = _running.Value;
        _running.Value = true;
        try { action(); }
        finally { _running.Value = outer; }
    }
}
