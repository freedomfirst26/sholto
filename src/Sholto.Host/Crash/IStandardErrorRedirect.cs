namespace Sholto.Host.Crash;

/// <summary>Points the process's error output (file descriptor 2) at a file.</summary>
public interface IStandardErrorRedirect
{
    /// <summary>What the error output is connected to now, as the kernel names it (<c>/dev/pts/3</c>,
    /// <c>socket:[123]</c>, <c>/dev/null</c>); null when it is closed or cannot be told.</summary>
    string? CurrentTarget();

    /// <summary>From now on everything written to the error output, by the runtime and by native libraries too, is
    /// appended to the existing file <paramref name="path"/>. False when it could not be done; nothing changed then.</summary>
    bool AppendTo(string path);
}
