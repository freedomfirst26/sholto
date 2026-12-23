using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.Data.Appearance;

namespace Sholto.App.Tests.Segments;

/// <summary>Neighbouring sections with the same label join into one, unless the energy steps clearly between
/// them, so a quiet passage and a loud one that share a label stay two sections.</summary>
public sealed class PhraseSectionCoalesceTests
{
    private readonly Beatgrid _grid = new(0.0, 60.0 / 174, 4, 600);
    private readonly WaveformPeaks _peaks = new([0f], [0f], [0f], [0f], [0f], 1024, 48000);

    private IReadOnlyList<SongSection> Run(SyntheticBarFeaturesBuilder b)
    {
        var options = new PhraseSectionOptions();
        var analyzer = new PhraseSectionAnalyzer(new FixedBarFeatureExtractor(b.Build().Features), new PhraseSectionLabeler(options), options);
        return analyzer.Analyze(_peaks, _grid, 48000).Sections;
    }

    private string Describe(IEnumerable<SongSection> s) => string.Join(" ", s.Select(x => $"{x.Kind}@{x.StartBar}+{x.Bars}"));

    /// <summary>A quiet passage, then a much louder one from bar 48 whose two halves have kick shares <paramref name="kick1"/> and
    /// <paramref name="kick2"/>. Below the drop threshold nothing is a Drop, so both passages are a plain Section.</summary>
    private SyntheticBarFeaturesBuilder QuietThenLoud(float kick1, float kick2) => new SyntheticBarFeaturesBuilder()
        .Add(16, 0.45f, 0.30f, 0.40f, 0.5f, 0.3f)
        .Add(32, 0.35f, 0.55f, 0.15f, 0.5f, 0f)
        .Add(16, 1.0f, 0.85f, 0.65f, kick1, 1.0f)
        .Add(32, 1.0f, 0.90f, 0.95f, kick2, 1.0f)
        .Add(16, 0.45f, 0.30f, 0.30f, 0.5f, 0.3f);

    /// <summary>A passage whose highs step up a little at bar 48, then a loud one from bar 64 with kick share <paramref name="loudKick"/>.</summary>
    private SyntheticBarFeaturesBuilder SmallStepThenLoud(float loudKick) => new SyntheticBarFeaturesBuilder()
        .Add(16, 0.45f, 0.30f, 0.40f, 0.5f, 0.3f)
        .Add(32, 0.60f, 0.30f, 0.30f, 0.25f, 0.5f)
        .Add(16, 0.60f, 0.75f, 0.75f, 1.0f, 0.5f)
        .Add(32, 1.0f, 0.90f, 0.95f, loudKick, 1.0f)
        .Add(16, 0.45f, 0.30f, 0.30f, 0.5f, 0.3f);

    [Fact]
    public void QuietThenLoud_SameLabel_StaysTwoSections()
    {
        var sections = Run(QuietThenLoud(0.25f, 0.25f));

        Assert.Equal("Intro@0+16 Section@16+32 Section@48+48 Outro@96+16", Describe(sections));
        Assert.Contains(sections, s => s.StartBar == 48);
    }

    [Fact]
    public void SmallStep_SameLabel_StillMerges()
    {
        var sections = Run(SmallStepThenLoud(0.25f));

        Assert.Equal("Intro@0+16 Section@16+48 Section@64+32 Outro@96+16", Describe(sections));
        Assert.DoesNotContain(sections, s => s.StartBar == 48);
    }

    [Fact]
    public void QuietThenLoudWithAKick_IsABuildThenOneDrop() =>
        Assert.Equal("Intro@0+16 Build@16+32 Drop@48+48 Outro@96+16", Describe(Run(QuietThenLoud(0.6f, 0.75f))));

    [Fact]
    public void SmallStepThenLoudWithAKick_IsABuildThenADrop() =>
        Assert.Equal("Intro@0+16 Section@16+32 Build@48+16 Drop@64+32 Outro@96+16", Describe(Run(SmallStepThenLoud(0.75f))));
}
