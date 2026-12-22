using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls;

/// <summary>Draws the vocal-clash warning over a deck's waveform.</summary>
internal interface IWaveformClashPainter
{
    /// <summary>x = (seconds - centreSec) * pxPerSec + width / 2, the same mapping as the vocal lane.</summary>
    void Draw(SKCanvas canvas, in WaveformClashLayer layer, (double Start, double End)[]? regions, float width, float height, double centreSec, double pxPerSec);
}
