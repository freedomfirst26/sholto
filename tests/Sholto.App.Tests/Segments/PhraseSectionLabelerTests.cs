using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.App.Tests.Segments;

/// <summary>Drum &amp; bass labelling, from bar features shaped like two-step DnB (kick on beat 1 and the "and" of 3).</summary>
public sealed class PhraseSectionLabelerTests
{
    private readonly PhraseSectionLabeler _labeler = new(new PhraseSectionOptions());

    private SectionKind[] Kinds(SyntheticBarFeaturesBuilder b)
    {
        var (features, spans) = b.Build();
        return _labeler.Label(features, spans).Select(s => s.Kind).ToArray();
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(0.75f)]
    public void TwoStepKick_AfterABreakdown_IsADrop(float kick)
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).Breakdown(16).Drop(32, kick).Breakdown(16).Drop(32, kick).Outro(16);

        var kinds = Kinds(b);

        Assert.Equal(SectionKind.Drop, kinds[2]);
        Assert.Equal(SectionKind.Drop, kinds[4]);
    }

    [Fact]
    public void KickBelowTheThreshold_IsNotADrop()
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).Breakdown(16).Drop(32, kick: 0.25f).Breakdown(16).Drop(32, kick: 0.25f).Outro(16);

        Assert.DoesNotContain(SectionKind.Drop, Kinds(b));
    }

    [Fact]
    public void DnbDrop_AfterABuildThatKeepsDrumsAndSub_IsADrop()
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).KeptDrumsBuild(16).Drop(32).KeptDrumsBuild(16).Drop(32).Outro(16);

        var kinds = Kinds(b);

        Assert.Equal([SectionKind.Intro, SectionKind.Build, SectionKind.Drop, SectionKind.Build, SectionKind.Drop, SectionKind.Outro], kinds);
    }

    [Fact]
    public void WithNoDrops_EverythingBetweenIntroAndOutroIsANeutralSection()
    {
        // Loud repeating blocks whose kick is too sparse for a drop: the no-drop path.
        var b = new SyntheticBarFeaturesBuilder().Intro(16);
        for (int i = 0; i < 3; i++) b.Add(16, 0.6f, 0.5f, 0.4f, 0.25f, 0.6f).Add(16, 0.8f, 0.7f, 0.6f, 0.25f, 0.8f);
        b.Outro(16);

        var kinds = Kinds(b);

        Assert.All(kinds[1..^1], k => Assert.Equal(SectionKind.Section, k));
        Assert.Equal(SectionKind.Intro, kinds[0]);
        Assert.Equal(SectionKind.Outro, kinds[^1]);
    }

    [Fact]
    public void TrackOpeningAtDropLevel_SaysDrop()
    {
        var b = new SyntheticBarFeaturesBuilder().Drop(16).Breakdown(16).Drop(32).Outro(16);

        var kinds = Kinds(b);

        Assert.Equal(SectionKind.Drop, kinds[0]);
    }
}
