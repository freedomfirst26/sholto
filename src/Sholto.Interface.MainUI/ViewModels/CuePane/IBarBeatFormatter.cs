namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>Writes a position the way both sides of the slide-out show it.</summary>
public interface IBarBeatFormatter
{
    /// <summary>"bar.beat" of <paramref name="sec"/>, 1-based from the first downbeat (4 beats a bar); "m:ss" when
    /// <paramref name="barPeriodSec"/> is 0 (no grid).</summary>
    string Format(double sec, double firstDownbeatSec, double barPeriodSec);
}
