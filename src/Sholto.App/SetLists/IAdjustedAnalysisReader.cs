using Sholto.App.Analysis.Analyzers;

namespace Sholto.App.SetLists;

/// <summary>Reads a song's stored analysis with the DJ's grid correction laid over it, as a deck shows it.</summary>
public interface IAdjustedAnalysisReader
{
    /// <summary>Null when the song has no stored analysis.</summary>
    Task<BasicAnalysis?> ReadAsync(string filePath);
}
