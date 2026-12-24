using Sholto.Host.Crash;

namespace Sholto.Host.Tests.Crash;

/// <summary>Crash sources that never raise anything.</summary>
internal sealed class SilentCrashSources : ICrashSources
{
    public event Action<Exception>? AppDomainUnhandled { add { } remove { } }
    public event Action<Exception>? TaskUnobserved { add { } remove { } }
    public event Action<Exception>? UiThreadUnhandled { add { } remove { } }
}
