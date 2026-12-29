namespace Sholto.Host.Crash;

/// <summary>Finds what the runtime or the C library printed when it gave up.</summary>
public interface IFatalErrorFinder
{
    /// <summary>The first fatal error in <paramref name="lines"/>, or null.</summary>
    FatalErrorText? Find(IEnumerable<string> lines);
}
