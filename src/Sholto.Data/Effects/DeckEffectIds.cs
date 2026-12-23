namespace Sholto.Data.Effects;

/// <summary>The id of every effect in a deck's chain, as carried by commands and events (<c>HoldPadEffect</c>,
/// <c>PadEffectLengthChanged</c>) and used to address an effect's parameters. Never shown to the DJ.</summary>
public static class DeckEffectIds
{
    public const string Trim = "trim";
    public const string Eq = "eq3";
    public const string Echo = "echo";
    public const string Roll = "roll";
    public const string Crush = "crush";
    public const string Trans = "trans";
    public const string Reverb = "reverb";
    public const string Flanger = "flanger";

    // Two different filters: the COLOR knob's, and the filter sweep on PAD FX1 pad 7. Never merge them.
    public const string ColorFilter = "filter";
    public const string FilterSweep = "filtersweep";
}
