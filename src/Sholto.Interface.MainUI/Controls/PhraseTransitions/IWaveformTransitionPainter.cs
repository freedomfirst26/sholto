using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.PhraseTransitions;

/// <summary>Draws a queued or running phrase transition over a deck's waveform.</summary>
internal interface IWaveformTransitionPainter
{
    /// <summary>x = (seconds - centreSec) * pxPerSec + width / 2, the same mapping as the vocal lane and the clash layer.</summary>
    void Draw(SKCanvas canvas, in WaveformTransitionLayer layer, float width, float height, double centreSec, double pxPerSec);
}
