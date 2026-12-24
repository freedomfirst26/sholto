namespace Sholto.App.Performance;

/// <summary>The beat length of each deck's pad effects (echo, roll, trans, reverb, flanger, filter sweep), and which of them
/// the BEAT arrows steer.</summary>
public interface IPadEffectLengths
{
    /// <summary>Make <paramref name="effectId"/> the deck's selected pad effect (a pad press does this) and report its length.</summary>
    void Select(int deck, string effectId);

    /// <summary>Halve (-1) or double (+1) the selected pad effect's length, clamped to its supported range. Deck -1 is the
    /// deck whose pad effect was selected last. Reports the new length.</summary>
    void Step(int deck, int steps);
}
