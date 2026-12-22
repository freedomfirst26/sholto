using Sholto.Data.Decks;
using Sholto.Interface.MainUI.Controls;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Tests.Controls;

/// <summary>The waveform's section band: it covers the visible width including the future side, scrolls with the
/// track, leaves a gap between sections, and draws nothing without sections.</summary>
public class WaveformSectionPainterTests
{
    // 400 px wide, playhead (centre) at 10 s, 10 px per second, bars of 2 s from 0: x = (sec - 10) * 10 + 200.
    private static readonly SKColor Red = new(255, 0, 0), Green = new(0, 255, 0), Gap = new(1, 2, 3);
    private readonly WaveformSectionPainter _painter = new();

    private SKBitmap Draw(IReadOnlyList<DeckSection>? sections)
    {
        var colours = new SKColor[(int)Enum.GetValues<DeckSectionKind>().Max() + 1];
        colours[(int)DeckSectionKind.Drop] = Red;
        colours[(int)DeckSectionKind.Build] = Green;
        var bmp = new SKBitmap(400, 20);
        using var canvas = new SKCanvas(bmp);
        canvas.Clear(SKColors.Black);
        _painter.Draw(canvas, new WaveformSectionLayer(sections, 0, 2, colours, Gap), 400, 10, 10);
        return bmp;
    }

    [Fact]
    public void No_sections_draws_nothing()
    {
        using var bmp = Draw(null);
        Assert.Equal(SKColors.Black, bmp.GetPixel(50, 2));
    }

    [Fact]
    public void Band_covers_past_and_future_sides_with_a_gap_between_sections()
    {
        // Drop bars 0-5 (0-10 s, x -> 100..200), Build bars 5-10 (10-20 s, x 200..300), Drop again to the right edge.
        using var bmp = Draw([new(DeckSectionKind.Drop, 0, 5), new(DeckSectionKind.Build, 5, 5), new(DeckSectionKind.Drop, 10, 20)]);
        Assert.Equal(Red, bmp.GetPixel(150, 2));
        Assert.Equal(Gap, bmp.GetPixel(200, 2));
        Assert.Equal(Green, bmp.GetPixel(250, 2));
        Assert.Equal(Red, bmp.GetPixel(399, 2));
        Assert.Equal(SKColors.Black, bmp.GetPixel(50, 2));                                  // before the first section
        Assert.Equal(SKColors.Black, bmp.GetPixel(150, (int)WaveformSectionPainter.BandHeight + 1)); // only the top band
    }
}
