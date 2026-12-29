namespace Sholto.App.Browsing;

/// <summary>Runs one background analysis of library songs at a time, whoever asks for it. App thread only.</summary>
public interface ILibraryAnalysisRunner
{
    bool IsRunning { get; }

    /// <summary>Start analysing <paramref name="paths"/>; <paramref name="report"/> is called on the app thread. False: a run
    /// is on, there is nothing to do, or there is no database.</summary>
    bool TryStart(IReadOnlyList<string> paths, Action<LibraryAnalysisProgress> report);

    void Cancel();
}
