using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Music;

namespace Sholto.App.Tests.Segments;

/// <summary>Drops start where the bass comes in and builds cover the whole riser (Alix Perez - Burning Babylon),
/// plus the one-bar last span that used to crash the labeller.</summary>
public sealed class PhraseSectionBuildStartTests
{
    private static SectionKind[] Kinds(SyntheticBarFeaturesBuilder b, MusicStyle style)
    {
        var (features, spans) = b.Build();
        return new PhraseSectionLabeler(new PhraseSectionOptions()).Label(features, spans, style).Select(s => s.Kind).ToArray();
    }

    /// <summary>Intro, groove, a riser (high up, no sub), then a drop whose first 16 bars have quieter hats.</summary>
    private static SyntheticBarFeaturesBuilder BurningBabylon() => new SyntheticBarFeaturesBuilder()
        .Add(8, .11f, .24f, .44f, .25f, 0).Add(24, .45f, .80f, .40f, .70f, .10f)
        .Add(8, .36f, .92f, 1.02f, .94f, 0).Add(8, .27f, 1.01f, .96f, .63f, 0)
        .Add(8, .97f, .87f, .61f, .59f, .90f).Add(8, .96f, .89f, .71f, .66f, .90f)
        .Add(32, 1, 1, .88f, .69f, 1).Outro(16);

    [Fact]
    public void Dnb_DropStartsWhereTheBassComesIn_AndTheBuildCoversTheWholeRiser()
    {
        var kinds = Kinds(BurningBabylon(), MusicStyle.Dance);

        Assert.Equal([SectionKind.Intro, SectionKind.Section, SectionKind.Build, SectionKind.Build,
            SectionKind.Drop, SectionKind.Drop, SectionKind.Drop, SectionKind.Outro], kinds);
    }

    [Fact]
    public void WithoutADanceGenre_QuietHatsStillMissTheDropLevel()
    {
        Assert.NotEqual(SectionKind.Drop, Kinds(BurningBabylon(), MusicStyle.Unknown)[4]);
    }

    [Fact]
    public void OneBarLastSpan_DoesNotThrow()
    {
        var (features, spans) = new SyntheticBarFeaturesBuilder().Intro(8).Add(1, .45f, .30f, .30f, .5f, .3f).Build();

        var sections = new PhraseSectionLabeler(new PhraseSectionOptions()).Label(features, spans, MusicStyle.Unknown);

        Assert.Equal(2, sections.Count);
    }
}
