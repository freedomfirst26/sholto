using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Data.Appearance;

namespace Sholto.Host.Tests.SetLists;

/// <summary>A section analyser that answers the sections the songs were given, phrase lines every 8 bars from bar 0. It knows
/// a song by its tempo, so no two songs may share one.</summary>
internal sealed class FixedSongSections(IReadOnlyList<FixtureSong> songs) : IPhraseSectionAnalyzer
{
    private const double SameBpm = 0.01;

    private readonly IReadOnlyList<FixtureSong> _songs = songs;

    public PhraseSectionAnalysis Analyze(WaveformPeaks peaks, Beatgrid grid, int sampleRate) =>
        new(new PhraseGrid(0), _songs.Single(song => Math.Abs(song.Bpm - grid.Bpm) < SameBpm).Sections(), []);
}
