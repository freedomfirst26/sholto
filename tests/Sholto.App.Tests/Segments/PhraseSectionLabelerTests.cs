using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Music;

namespace Sholto.App.Tests.Segments;

/// <summary>Drum &amp; bass labelling, from bar features shaped like two-step DnB (kick on beat 1 and the "and" of 3).</summary>
public sealed class PhraseSectionLabelerTests
{
    private readonly PhraseSectionLabeler _labeler = new(new PhraseSectionOptions());

    private SectionKind[] Kinds(SyntheticBarFeaturesBuilder b, MusicStyle style)
    {
        var (features, spans) = b.Build();
        return _labeler.Label(features, spans, style).Select(s => s.Kind).ToArray();
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(0.75f)]
    public void TwoStepKick_AfterABreakdown_IsADrop_EvenWithNoGenre(float kick)
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).Breakdown(16).Drop(32, kick).Breakdown(16).Drop(32, kick).Outro(16);

        var kinds = Kinds(b, MusicStyle.Unknown);

        Assert.Equal(SectionKind.Drop, kinds[2]);
        Assert.Equal(SectionKind.Drop, kinds[4]);
    }

    [Fact]
    public void KickBelowTheThreshold_IsNotADrop()
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).Breakdown(16).Drop(32, kick: 0.25f).Breakdown(16).Drop(32, kick: 0.25f).Outro(16);

        Assert.DoesNotContain(SectionKind.Drop, Kinds(b, MusicStyle.Unknown));
    }

    [Fact]
    public void DnbDrop_AfterABuildThatKeepsDrumsAndSub_IsADrop()
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).KeptDrumsBuild(16).Drop(32).KeptDrumsBuild(16).Drop(32).Outro(16);

        var kinds = Kinds(b, MusicStyle.Dance);

        Assert.Equal([SectionKind.Intro, SectionKind.Build, SectionKind.Drop, SectionKind.Build, SectionKind.Drop, SectionKind.Outro], kinds);
    }

    [Fact]
    public void WithoutADanceGenre_TheKeptDrumsBuildIsNoRelease_SoTheLoudRunStaysChorus()
    {
        // A pop verse before a louder chorus looks the same; outside dance music it must not become a Drop.
        var b = new SyntheticBarFeaturesBuilder().Intro(16).KeptDrumsBuild(16).Drop(32).KeptDrumsBuild(16).Drop(32).Outro(16);

        var kinds = Kinds(b, MusicStyle.Song);

        Assert.DoesNotContain(SectionKind.Drop, kinds);
        Assert.Contains(SectionKind.Chorus, kinds);
    }

    [Fact]
    public void DanceStyle_WithNoDrops_NeverSaysVerseOrChorus()
    {
        // Loud repeating blocks whose kick is too sparse for a drop: the no-drop path, which says Verse / Chorus for songs.
        var b = new SyntheticBarFeaturesBuilder().Intro(16);
        for (int i = 0; i < 3; i++) b.Add(16, 0.6f, 0.5f, 0.4f, 0.25f, 0.6f).Add(16, 0.8f, 0.7f, 0.6f, 0.25f, 0.8f);
        b.Outro(16);

        var kinds = Kinds(b, MusicStyle.Dance);

        Assert.DoesNotContain(SectionKind.Verse, kinds);
        Assert.DoesNotContain(SectionKind.Chorus, kinds);
        Assert.Equal(SectionKind.Intro, kinds[0]);
        Assert.Equal(SectionKind.Outro, kinds[^1]);
    }

    [Theory]
    [InlineData(MusicStyle.Unknown)]
    [InlineData(MusicStyle.Song)]
    public void UnknownOrSongStyle_WithNoDrops_KeepsVerseAndChorus(MusicStyle style)
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16);
        for (int i = 0; i < 3; i++) b.Add(16, 0.6f, 0.5f, 0.4f, 0.25f, 0.6f).Add(16, 0.8f, 0.7f, 0.6f, 0.25f, 0.8f);
        b.Outro(16);

        var kinds = Kinds(b, style);

        Assert.Contains(SectionKind.Verse, kinds);
        Assert.Contains(SectionKind.Chorus, kinds);
    }

    [Fact]
    public void DanceTrack_OpeningAtDropLevel_SaysDropNotChorus()
    {
        var b = new SyntheticBarFeaturesBuilder().Drop(16).Breakdown(16).Drop(32).Outro(16);

        var kinds = Kinds(b, MusicStyle.Dance);

        Assert.Equal(SectionKind.Drop, kinds[0]);
        Assert.DoesNotContain(SectionKind.Chorus, kinds);
    }
}
