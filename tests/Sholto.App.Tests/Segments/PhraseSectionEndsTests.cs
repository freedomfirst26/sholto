using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Music;
using Sholto.Data.Appearance;

namespace Sholto.App.Tests.Segments;

/// <summary>The intro starts and the outro ends on phrase lines, so leading silence and the file's tail no longer
/// show as 18-, 15- or 12-bar intros and outros.</summary>
public sealed class PhraseSectionEndsTests
{
    private readonly Beatgrid _grid = new(0.0, 60.0 / 174, 4, 600);
    private readonly WaveformPeaks _peaks = new([0f], [0f], [0f], [0f], [0f], 1024, 48000);

    private PhraseSectionAnalysis Run(SyntheticBarFeaturesBuilder b)
    {
        var options = new PhraseSectionOptions();
        var analyzer = new PhraseSectionAnalyzer(new FixedBarFeatureExtractor(b.Build().Features), new PhraseSectionLabeler(options), options);
        return analyzer.Analyze(_peaks, _grid, 48000, MusicStyle.Dance);
    }

    [Fact]
    public void LeadingSilence_IntroStartsOnThePhraseLine_AndTheTailOutroRunsToTheNextLine()
    {
        // 5 silent bars, so the music starts at bar 5; drops from bar 24 put the phrase lines on multiples of 8;
        // the file ends 12 bars after the last drop, at bar 116.
        var b = new SyntheticBarFeaturesBuilder().Silence(5).Intro(19).Drop(32).Breakdown(16).Drop(32).Outro(12);

        var (phrases, sections, _) = Run(b);

        Assert.Equal(0, phrases.PhaseBar);
        Assert.Equal(new SongSection(SectionKind.Intro, 0, 24), sections[0]);
        Assert.Equal(new SongSection(SectionKind.Outro, 104, 16), sections[^1]);
        Assert.All(sections, s => Assert.True(phrases.IsPhraseLine(s.StartBar) && s.Bars % phrases.PhraseBars == 0,
            string.Join(" ", sections.Select(x => $"{x.Kind}@{x.StartBar}+{x.Bars}"))));
    }

    [Fact]
    public void MusicStartingOnALine_AndEndingOnALine_IsUnchanged()
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).Drop(32).Breakdown(16).Drop(32).Outro(16);

        var (_, sections, _) = Run(b);

        Assert.Equal(0, sections[0].StartBar);
        Assert.Equal(16, sections[0].Bars);
        Assert.Equal(112, sections[^1].EndBar);
    }
}
