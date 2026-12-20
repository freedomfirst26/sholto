namespace Sholto.Interface.MainUI.Controls;

/// <summary>Snaps the deck's scroll so the baked waveform lands on whole device pixels. The detail bake runs at
/// 150 columns a second (320 samples at 48 kHz per column), about 2.5 device px per 60 Hz frame at one device pixel per
/// column, so the source window's left edge otherwise sits at a different sub-pixel phase every frame and the
/// bilinear blit swings per-column detail between sharp and smeared — the waveform flickers as it goes
/// past. Snapping the window's left edge to a whole DEVICE pixel (not a logical one: on a 1.25× display a
/// logical pixel is 1.25 device pixels) holds the phase, at the cost of the scroll stepping 2,3,2,3 px
/// instead of 2.5 every frame (the position it snaps is the draw-time extrapolated playhead, see <see cref="PlayheadExtrapolator"/>,
/// so the steps are even). Held by the control like <see cref="WaveformPaints"/>; pure
/// arithmetic, nothing allocated per frame.</summary>
public sealed class WaveformScrollSnap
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
    public double SnapPosition(double playPosition, int totalPeaks, int dstW, double playbackSpeed,
        double deviceScale, double originDeviceX)
    {
        if (totalPeaks <= 0 || playbackSpeed <= 0 || deviceScale <= 0) return playPosition;
        double halfWindow = dstW * playbackSpeed / 2.0;
        double left = playPosition * totalPeaks - halfWindow;
        double snappedLeft = SnapLeft(left, deviceScale / playbackSpeed, originDeviceX);
        return (snappedLeft + halfWindow) / totalPeaks;
    }

    /// <summary>The source column (fractional) to put at the control's left edge so that column
    /// boundaries fall on whole device pixels: the nearest value to <paramref name="leftColumn"/> for which
    /// <c>originDeviceX − left · devicePerColumn</c> is an integer.</summary>
    public double SnapLeft(double leftColumn, double devicePerColumn, double originDeviceX) =>
        (originDeviceX - Math.Round(originDeviceX - leftColumn * devicePerColumn)) / devicePerColumn;
}
