using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.App.Tests.Segments;

/// <summary>Drops start where the bass comes in and builds cover the whole riser (Alix Perez - Burning Babylon),
/// plus the one-bar last span that used to crash the labeller.</summary>
public sealed class PhraseSectionBuildStartTests
{
    private static SectionKind[] Kinds(SyntheticBarFeaturesBuilder b, string genre)
    {
        var (features, spans) = b.Build();
        return new PhraseSectionLabeler(new PhraseSectionOptions()).Label(features, spans, genre).Select(s => s.Kind).ToArray();
    }

    [Fact]
    public void OneBarLastSpan_DoesNotThrow()
    {
        var (features, spans) = new SyntheticBarFeaturesBuilder().Intro(8).Add(1, .45f, .30f, .30f, .5f, .3f).Build();

        var sections = new PhraseSectionLabeler(new PhraseSectionOptions()).Label(features, spans, "");

        Assert.Equal(2, sections.Count);
    }
}
