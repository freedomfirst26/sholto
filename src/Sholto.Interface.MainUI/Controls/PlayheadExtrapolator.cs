namespace Sholto.Interface.MainUI.Controls;

/// <summary>Turns the audio callback's coarse position stamps into a playhead that moves a little every drawn frame. The audio
/// engine moves the position once per buffer (20 ms), the screen draws every ~16 ms, so drawing the raw position stalls about one
/// frame in six; this carries the last stamped position forward by the time elapsed since it was true. Pure arithmetic and one
/// remembered value (the last position it handed out); nothing allocated. One instance per drawing surface, one thread.</summary>
public sealed class PlayheadExtrapolator(double maxExtrapolationSec, double jumpSec, long ticksPerSecond)
{
    private readonly double _maxExtrapolationSec = maxExtrapolationSec;
    private readonly double _jumpSec = jumpSec;
    private readonly double _ticksPerSecond = ticksPerSecond;
    private double _shown;
    private bool _hasShown;

    /// <summary>The position (same unit as <paramref name="anchorPos"/>) to draw at <paramref name="nowTicks"/>.</summary>
    /// <param name="anchorPos">The position at <paramref name="anchorTicks"/>.</param>
    /// <param name="ratePerSec">Position units per second while advancing.</param>
    /// <param name="isAdvancing">False when paused, scrubbed or scratched: the raw position is returned and the memory reset.</param>
    public double At(double anchorPos, long anchorTicks, double ratePerSec, bool isAdvancing, long nowTicks)
    {
        if (!isAdvancing || ratePerSec <= 0 || anchorTicks == 0)
        {
            _shown = anchorPos;
            _hasShown = true;
            return anchorPos;
        }
        double elapsed = Math.Clamp((nowTicks - anchorTicks) / _ticksPerSecond, 0.0, _maxExtrapolationSec);
        double value = anchorPos + elapsed * ratePerSec;
        if (_hasShown)
        {
            double delta = value - _shown;
            double jump = _jumpSec * ratePerSec;
            // A small step back is estimation noise (the next stamp arrived a hair earlier than predicted): hold. A big move
            // either way is a real jump (seek, loop wrap, hot cue): follow it at once.
            if (delta < 0 && -delta < jump) value = _shown;
        }
        _shown = value;
        _hasShown = true;
        return value;
    }
}
