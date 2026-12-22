using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Music;
using Sholto.Data.Appearance;

namespace Sholto.App.Tests.Decks;

/// <summary>A phrase analyzer that records the music style of every call and finds no sections.</summary>
internal sealed class RecordingPhraseSectionAnalyzer : IPhraseSectionAnalyzer
{
    public List<MusicStyle> Styles { get; } = [];

    public PhraseSectionAnalysis Analyze(WaveformPeaks peaks, Beatgrid grid, int sampleRate, MusicStyle style)
    {
        Styles.Add(style);
        return new PhraseSectionAnalysis(new PhraseGrid(0), [], []);
    }
}
