namespace Sholto.Host.Crash;

/// <summary>Names the files each run keeps its error output in, one per run.</summary>
public interface IRunErrorFileNames
{
    /// <summary>Matches every run's file in the logs folder.</summary>
    string SearchPattern { get; }

    string NameOf(RunErrorFile run);

    /// <summary>The name the file has while it is being made, before it is locked: no other instance looks at it.</summary>
    string PendingNameOf(RunErrorFile run);

    bool TryRead(string path, out RunErrorFile run);
}
