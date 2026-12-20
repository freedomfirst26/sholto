namespace Sholto.App.BeatFx;

/// <summary>Remembers whether the pad FX or the Beat FX section was touched last. App thread only.</summary>
public sealed class BeatArrowFocus : IBeatArrowFocus
{
    public bool BeatFxHasFocus { get; private set; }

    public void PadFxTouched() => BeatFxHasFocus = false;

    public void BeatFxTouched() => BeatFxHasFocus = true;
}
