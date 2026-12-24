using System.Globalization;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>See <see cref="IBarBeatFormatter"/>.</summary>
public sealed class BarBeatFormatter : IBarBeatFormatter
{
    private const int BeatsPerBar = 4;
    // A position this close below a beat line counts as on it (float noise in seconds → beats).
    private const double BeatEpsilon = 1e-6;

    public string Format(double sec, double firstDownbeatSec, double barPeriodSec)
    {
        if (barPeriodSec <= 0)
        {
            var t = TimeSpan.FromSeconds(Math.Max(0, sec));
            return string.Create(CultureInfo.InvariantCulture, $"{(int)t.TotalMinutes}:{t.Seconds:00}");
        }
        double beatSec = barPeriodSec / BeatsPerBar;
        long beats = (long)Math.Floor((sec - firstDownbeatSec) / beatSec + BeatEpsilon);
        long bar = (long)Math.Floor((double)beats / BeatsPerBar);
        long beat = beats - bar * BeatsPerBar;
        return string.Create(CultureInfo.InvariantCulture, $"{bar + 1}.{beat + 1}");
    }
}
