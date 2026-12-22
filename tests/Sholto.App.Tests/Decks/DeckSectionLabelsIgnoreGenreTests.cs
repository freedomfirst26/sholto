using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Library;
using Sholto.App.Tests.Segments;
using Xunit;

namespace Sholto.App.Tests.Decks;

/// <summary>A track's genre tag has no say in how its sections are labelled.</summary>
public class DeckSectionLabelsIgnoreGenreTests
{
    private IReadOnlyList<SongSection> SectionsOf(string genre)
    {
        // Quieter and louder blocks in turn, both with drums and bass: once read as Verse / Chorus without a dance genre.
        var b = new SyntheticTrackBuilder(128);
        for (int i = 0; i < 3; i++) b.Add(SectionKind.Section, 16).Add(SectionKind.Bridge, 16);
        var rig = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create()));

        rig.Session.BeginLoad(new Track("/tmp/a.mp3", "T", "A", TimeSpan.FromMinutes(3), genre));
        rig.Ports.Loading.Analysis.Set(b.Build().Analysis);
        return rig.Session.Sections;
    }

    [Fact]
    public void A_track_with_no_genre_tag_gets_the_same_labels_as_one_tagged_Techno()
    {
        var untagged = SectionsOf("");

        Assert.Contains(untagged, s => s.Kind == SectionKind.Drop);
        Assert.Equal(SectionsOf("Techno"), untagged);
    }
}
