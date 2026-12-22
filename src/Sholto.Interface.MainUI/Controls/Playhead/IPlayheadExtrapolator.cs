namespace Sholto.Interface.MainUI.Controls.Playhead;

/// <summary>Carries a playhead forward from its last stamped position to the instant a frame is drawn.</summary>
public interface IPlayheadExtrapolator
{
    /// <summary>The position (same unit as <paramref name="anchorPos"/>) to draw at <paramref name="nowTicks"/>.</summary>
    /// <param name="anchorPos">The position at <paramref name="anchorTicks"/>.</param>
    /// <param name="ratePerSec">Position units per second while advancing.</param>
    /// <param name="isAdvancing">False when paused, scrubbed or scratched: the raw position is returned and the memory reset.</param>
    double At(double anchorPos, long anchorTicks, double ratePerSec, bool isAdvancing, long nowTicks);
}
