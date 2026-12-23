namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>One deck's bar grid as the screen knows it from <c>DeckSectionsChanged</c>: bar <c>b</c> starts at
/// <c>FirstDownbeatSec + b * BarPeriodSec</c> track seconds. A <paramref name="BarPeriodSec"/> of 0 or less means the
/// deck has no grid yet.</summary>
public readonly record struct DeckBarClock(double FirstDownbeatSec, double BarPeriodSec)
{
    /// <summary>True when the deck has a usable bar grid.</summary>
    public bool HasGrid => BarPeriodSec > 0;

    /// <summary>Track seconds at bar <paramref name="bar"/> (fractional bars allowed).</summary>
    public double Seconds(double bar) => FirstDownbeatSec + bar * BarPeriodSec;

    /// <summary>The bar (fractional) at <paramref name="seconds"/> track seconds.</summary>
    public double Bar(double seconds) => (seconds - FirstDownbeatSec) / BarPeriodSec;
}
