namespace Sholto.Interface.MainUI.Controls;

/// <summary>Snaps the scrolling waveform's draw position to whole device pixels.</summary>
public interface IWaveformScrollSnap
{
    /// <summary>The play position (0..1) to draw this frame instead of <paramref name="playPosition"/>,
    /// chosen so the first visible source column's left edge maps to a whole device pixel. Every
    /// overlay must use the same returned position so the grid, loop, vocal lane and markers stay locked
    /// to the body. Returns the input unchanged when there is nothing to snap against.</summary>
    /// <param name="totalPeaks">Columns in the baked image (bake columns, not grid peaks).</param>
    /// <param name="dstW">Control width in logical pixels.</param>
    /// <param name="playbackSpeed">Bake columns per logical pixel.</param>
    /// <param name="deviceScale">Device pixels per logical pixel (the canvas' TotalMatrix.ScaleX).</param>
    /// <param name="originDeviceX">Device x of the control's left edge (TotalMatrix.TransX).</param>
    double SnapPosition(double playPosition, int totalPeaks, int dstW, double playbackSpeed,
        double deviceScale, double originDeviceX);
}
