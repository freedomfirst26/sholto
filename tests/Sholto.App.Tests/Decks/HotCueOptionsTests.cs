using Sholto.App.Decks;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>The hot-cue options keep their documented defaults.</summary>
public class HotCueOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var options = new HotCueOptions();

        Assert.Equal(CueColour.Green, options.DefaultColour);
        Assert.True(options.SnapToBeat);
        Assert.True(options.ColourBySection);
        Assert.Equal(new Dictionary<DeckSectionKind, CueColour>
        {
            [DeckSectionKind.Intro] = CueColour.Aqua,
            [DeckSectionKind.Build] = CueColour.Yellow,
            [DeckSectionKind.Drop] = CueColour.Red,
            [DeckSectionKind.Breakdown] = CueColour.Purple,
            [DeckSectionKind.Verse] = CueColour.Blue,
            [DeckSectionKind.Chorus] = CueColour.Orange,
            [DeckSectionKind.Bridge] = CueColour.Pink,
            [DeckSectionKind.Outro] = CueColour.Green,
        }, options.SectionColours);
        Assert.Equal(new Dictionary<DeckSectionKind, string>
        {
            [DeckSectionKind.Intro] = "INTRO",
            [DeckSectionKind.Build] = "BUILD",
            [DeckSectionKind.Drop] = "DROP",
            [DeckSectionKind.Breakdown] = "BREAK",
            [DeckSectionKind.Verse] = "VERSE",
            [DeckSectionKind.Chorus] = "CHORUS",
            [DeckSectionKind.Bridge] = "BRIDGE",
            [DeckSectionKind.Outro] = "OUTRO",
            [DeckSectionKind.Section] = "PART",
        }, options.SectionNames);
    }
}
