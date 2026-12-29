namespace Sholto.Music;

/// <summary>A song's evenly spaced bars. Bars count from 0 at the first downbeat; a position before it is negative.</summary>
/// <param name="FirstDownbeatSec">Track seconds of bar 0.</param>
/// <param name="BarPeriodSec">Seconds per bar; 0 when the song has no grid.</param>
public readonly record struct BarGrid(double FirstDownbeatSec, double BarPeriodSec)
{
    /// <summary>True when there are bars to count.</summary>
    public bool HasGrid => BarPeriodSec > 0;

    /// <summary>Track seconds at <paramref name="bar"/> (part bars allowed).</summary>
    public double SecondsAt(double bar) => FirstDownbeatSec + bar * BarPeriodSec;

    /// <summary>The bar at <paramref name="seconds"/>, with its fraction; round it down for the whole bar. Not a finite
    /// number without a grid, so check <see cref="HasGrid"/> first: what to show then differs per caller.</summary>
    public double BarAt(double seconds) => (seconds - FirstDownbeatSec) / BarPeriodSec;
}
