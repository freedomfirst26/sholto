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

    // Parameter ids and limits, as the engine knows them.
    /// <summary>The wet/dry mix, the last parameter of every effect.</summary>
    public const int MixParam = 100;
    public const int TrimPositionParam = 1;
    public const int TrimAutoGainParam = 2;
    /// <summary>The widest auto gain the trim accepts either way, in dB (a guard; the App's options set the real range).</summary>
    public const double TrimAutoGainLimitDb = 24.0;
    /// <summary>The trim knob's starting position: the centre, unity.</summary>
    public const double TrimDefaultPosition = 0.5;
    /// <summary>The switch and the length in beats of echo, roll, reverb, flanger and filter sweep.</summary>
    public const int BeatSyncedEnabledParam = 0;
    public const int BeatSyncedBeatsParam = 1;
    public const int TransEnabledParam = 0;
    public const int TransBeatsParam = 1;
    public const float CrushDefaultAmount = 0.5f;
}
