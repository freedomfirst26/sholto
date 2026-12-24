namespace Sholto.Host.Crash;

/// <summary>Shows a run's captured error output where it used to go (the terminal Sholto was started from).</summary>
public interface IErrorOutputMirror
{
    /// <summary>Starts copying what is added to <paramref name="path"/> after its first <paramref name="skipBytes"/>
    /// bytes to the error output as it is now. Call before that output is redirected. May throw.</summary>
    void Start(string path, long skipBytes);
}
