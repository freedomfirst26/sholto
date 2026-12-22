namespace Sholto.App.ExternalTools.Processes;

/// <summary>Does nothing: platforms without POSIX signals.</summary>
public sealed class NullProcessTreeSignaller : IProcessTreeSignaller
{
    public void Stop(int rootPid) { }
    public void Continue(int rootPid) { }
}
