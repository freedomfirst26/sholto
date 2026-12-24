namespace Sholto.App.Decks;

/// <summary>One stem group of a deck by number (see <see cref="StemGroups"/>).</summary>
public static class DeckStemExtensions
{
    /// <summary>The group's own switch, as its pad shows it.</summary>
    public static bool IsStemActive(this IDeckSession deck, int group) => group switch
    {
        StemGroups.Drums => deck.DrumsActive,
        StemGroups.Vocals => deck.VocalsActive,
        _ => deck.InstrumentalActive,
    };

    /// <summary>The group's level as the DJ set it, whether or not it is switched on.</summary>
    public static double StemLevel(this IDeckSession deck, int group) => group switch
    {
        StemGroups.Drums => deck.DrumsLevel,
        StemGroups.Vocals => deck.VocalsLevel,
        _ => deck.InstrumentalLevel,
    };

    /// <summary>What a stem pad does: flip the switch, which tells the pads and the screen, and the audio with it.</summary>
    public static void SwitchStem(this IDeckSession deck, int group, bool on)
    {
        switch (group)
        {
            case StemGroups.Drums: deck.DrumsActive = on; break;
            case StemGroups.Vocals: deck.VocalsActive = on; break;
            case StemGroups.Instrumental: deck.InstrumentalActive = on; break;
        }
        deck.Stems.SetStemGroup(group, on);
    }
}
