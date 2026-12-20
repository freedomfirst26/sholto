using Sholto.Data;

namespace Sholto.App.Decks;

/// <summary>How hot cues are set, supplied via the standard <c>IOptions&lt;HotCueOptions&gt;</c> pipeline.</summary>
public sealed class HotCueOptions
{
    /// <summary>The colour a new hot cue gets (also for a section with no colour of its own).</summary>
    public CueColour DefaultColour { get; set; } = CueColour.Green;

    /// <summary>Snap a new hot cue to the nearest analysed beat (Rekordbox's quantize); off keeps the raw playhead.</summary>
    public bool SnapToBeat { get; set; } = true;

    /// <summary>A new hot cue takes the colour of the song section it is set in (<see cref="SectionColours"/>);
    /// it is stored then and never recoloured. Off: every new cue gets <see cref="DefaultColour"/>.</summary>
    public bool ColourBySection { get; set; } = true;

    /// <summary>The colour of a cue set in each kind of section. Kinds missing here (the neutral section) use <see cref="DefaultColour"/>.</summary>
    public Dictionary<DeckSectionKind, CueColour> SectionColours { get; set; } = new()
    {
        [DeckSectionKind.Intro] = CueColour.Aqua,
        [DeckSectionKind.Build] = CueColour.Yellow,
        [DeckSectionKind.Drop] = CueColour.Red,
        [DeckSectionKind.Breakdown] = CueColour.Purple,
        [DeckSectionKind.Verse] = CueColour.Blue,
        [DeckSectionKind.Chorus] = CueColour.Orange,
        [DeckSectionKind.Bridge] = CueColour.Pink,
        [DeckSectionKind.Outro] = CueColour.Green,
    };

    /// <summary>The word in a cue's automatic name for each kind of section ("DROP 1").</summary>
    public Dictionary<DeckSectionKind, string> SectionNames { get; set; } = new()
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
    };
}
