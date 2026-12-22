using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.Interface.Bench.Phrases;

/// <summary>Builds the per-track result: labels set against what the analyser produced.</summary>
public interface IPhraseTrackResultFactory
{
    /// <summary>Rounds each label to the nearest downbeat of <paramref name="grid"/>, finds the nearest boundary among
    /// <paramref name="analysis"/>'s sections, and ties each boundary back to the change point it was snapped from.</summary>
    PhraseTrackResult Create(string title, Beatgrid grid, IReadOnlyList<double> labelSecs, PhraseSectionAnalysis analysis);
}
