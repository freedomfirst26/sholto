namespace Sholto.App.ExternalTools.Processes;

/// <summary>Stops and resumes a process and everything it started.</summary>
public interface IProcessTreeSignaller
{
    /// <summary>Freezes the process and all its descendants (SIGSTOP).</summary>
    void Stop(int rootPid);

    /// <summary>Resumes them (SIGCONT).</summary>
    void Continue(int rootPid);
}
