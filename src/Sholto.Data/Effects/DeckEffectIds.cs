namespace Sholto.Data.Effects;

/// <summary>The id of every effect in a deck's chain, as carried by commands and events (<c>HoldPadEffect</c>,
/// <c>BeatFxLengthChanged</c>, <c>BeatFxChanged</c>) and used to address an effect's parameters. Never shown to the DJ.</summary>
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
    public const string BeatFxRack = "beatfx";

    // Two different filters share the value "filter": the COLOR knob's filter in the deck chain, and the Beat FX catalogue's
    // name for the filter sweep, whose own id in the chain is "filtersweep". Never merge them.
    public const string ColorFilter = "filter";
    public const string BeatFxFilter = "filter";
    public const string FilterSweep = "filtersweep";
}
