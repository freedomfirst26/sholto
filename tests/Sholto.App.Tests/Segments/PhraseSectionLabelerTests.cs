using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.App.Tests.Segments;

/// <summary>Drum &amp; bass labelling, from bar features shaped like two-step DnB (kick on beat 1 and the "and" of 3).</summary>
public sealed class PhraseSectionLabelerTests
{
    private const string DrumAndBass = "Drum & Bass";

    private readonly PhraseSectionLabeler _labeler = new(new PhraseSectionOptions());

    private SectionKind[] Kinds(SyntheticBarFeaturesBuilder b, string genre)
    {
        var (features, spans) = b.Build();
        return _labeler.Label(features, spans, genre).Select(s => s.Kind).ToArray();
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(0.75f)]
    public void TwoStepKick_AfterABreakdown_IsADrop_EvenWithNoGenre(float kick)
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).Breakdown(16).Drop(32, kick).Breakdown(16).Drop(32, kick).Outro(16);

        var kinds = Kinds(b, "");

        Assert.Equal(SectionKind.Drop, kinds[2]);
        Assert.Equal(SectionKind.Drop, kinds[4]);
    }

    [Fact]
    public void KickBelowTheThreshold_IsNotADrop()
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).Breakdown(16).Drop(32, kick: 0.25f).Breakdown(16).Drop(32, kick: 0.25f).Outro(16);

        Assert.DoesNotContain(SectionKind.Drop, Kinds(b, ""));
    }

    [Fact]
    public void DnbDrop_AfterABuildThatKeepsDrumsAndSub_IsADrop()
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16).KeptDrumsBuild(16).Drop(32).KeptDrumsBuild(16).Drop(32).Outro(16);

        var kinds = Kinds(b, DrumAndBass);

        Assert.Equal([SectionKind.Intro, SectionKind.Build, SectionKind.Drop, SectionKind.Build, SectionKind.Drop, SectionKind.Outro], kinds);
    }

    [Fact]
    public void WithoutADanceGenre_TheKeptDrumsBuildIsNoRelease_SoTheLoudRunStaysChorus()
    {
        // A pop verse before a louder chorus looks the same; outside dance music it must not become a Drop.
        var b = new SyntheticBarFeaturesBuilder().Intro(16).KeptDrumsBuild(16).Drop(32).KeptDrumsBuild(16).Drop(32).Outro(16);

        var kinds = Kinds(b, "Pop");

        Assert.DoesNotContain(SectionKind.Drop, kinds);
        Assert.Contains(SectionKind.Chorus, kinds);
    }

    [Theory]
    [InlineData(DrumAndBass)]
    [InlineData("drum and bass")]
    [InlineData("Drum'n'Bass")]
    [InlineData("DnB")]
    [InlineData("Liquid Funk")]
    [InlineData("Jungle")]
    [InlineData("Tech House")]
    [InlineData("Techno")]
    [InlineData("Dubstep")]
    public void DanceGenre_WithNoDrops_NeverSaysVerseOrChorus(string genre)
    {
        // Loud repeating blocks whose kick is too sparse for a drop: the no-drop path, which says Verse / Chorus for songs.
        var b = new SyntheticBarFeaturesBuilder().Intro(16);
        for (int i = 0; i < 3; i++) b.Add(16, 0.6f, 0.5f, 0.4f, 0.25f, 0.6f).Add(16, 0.8f, 0.7f, 0.6f, 0.25f, 0.8f);
        b.Outro(16);

        var kinds = Kinds(b, genre);

        Assert.DoesNotContain(SectionKind.Verse, kinds);
        Assert.DoesNotContain(SectionKind.Chorus, kinds);
        Assert.Equal(SectionKind.Intro, kinds[0]);
        Assert.Equal(SectionKind.Outro, kinds[^1]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Pop")]
    [InlineData("Rock")]
    public void UnknownOrSongGenre_WithNoDrops_KeepsVerseAndChorus(string genre)
    {
        var b = new SyntheticBarFeaturesBuilder().Intro(16);
        for (int i = 0; i < 3; i++) b.Add(16, 0.6f, 0.5f, 0.4f, 0.25f, 0.6f).Add(16, 0.8f, 0.7f, 0.6f, 0.25f, 0.8f);
        b.Outro(16);

        var kinds = Kinds(b, genre);

        Assert.Contains(SectionKind.Verse, kinds);
        Assert.Contains(SectionKind.Chorus, kinds);
    }

    [Fact]
    public void DanceTrack_OpeningAtDropLevel_SaysDropNotChorus()
    {
        var b = new SyntheticBarFeaturesBuilder().Drop(16).Breakdown(16).Drop(32).Outro(16);

        var kinds = Kinds(b, DrumAndBass);

        Assert.Equal(SectionKind.Drop, kinds[0]);
        Assert.DoesNotContain(SectionKind.Chorus, kinds);
    }
}
