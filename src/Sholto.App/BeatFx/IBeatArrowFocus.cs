namespace Sholto.App.BeatFx;

/// <summary>Which section the BEAT ◀ ▶ arrows steer: the pad FX or the Beat FX unit, whichever was touched last.</summary>
public interface IBeatArrowFocus
{
    /// <summary>A pad beat effect (echo, roll, trans) was pressed: the arrows go back to the pads.</summary>
    void PadFxTouched();

    /// <summary>The Beat FX section was touched: the arrows steer the unit.</summary>
    void BeatFxTouched();

    /// <summary>True when the arrows steer the Beat FX unit. False until the Beat FX section is first touched.</summary>
    bool BeatFxHasFocus { get; }
}
