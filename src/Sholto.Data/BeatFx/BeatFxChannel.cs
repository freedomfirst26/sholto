namespace Sholto.Data.BeatFx;

/// <summary>Which deck the Beat FX unit plays on: deck 1, deck 2, or the same effect on both (CH SELECT "1&amp;2").</summary>
public enum BeatFxChannel
{
    /// <summary>Deck 1 only.</summary>
    Deck1,

    /// <summary>Deck 2 only.</summary>
    Deck2,

    /// <summary>Both decks, the same effect on each.</summary>
    Both,
}
