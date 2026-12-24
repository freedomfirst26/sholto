using Avalonia.Media;
using Sholto.Data.Appearance;
using Sholto.Data.Decks;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Controls.Minimap;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using SkiaSharp;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <inheritdoc cref="ISetSongStripPainter"/>
/// <remarks>The waveform is the deck minimap's own, in the style the DJ chose, so a song looks the same in both.</remarks>
public sealed class SetSongStripPainter(IMinimapRenderer minimap, IMinimapGeometry geometry) : ISetSongStripPainter
{
    private const double SectionLineHeight = 3;
    private const double WaveTop = 4;
    private const double NeutralSectionOpacity = 1 / 3.0;   // a section of no kind is a quiet grey, as on the minimap

    private readonly IMinimapRenderer _minimap = minimap;
    private readonly IMinimapGeometry _geometry = geometry;

    public SKImage? Paint(SetSongStripLook look, SongOverview? overview)
    {
        int waveTop = (int)Math.Round(WaveTop * look.Scale);
        if (look.PixelWidth <= 0 || look.PixelHeight <= waveTop) return null;

        using var surface = SKSurface.Create(new SKImageInfo(look.PixelWidth, look.PixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul));
        surface.Canvas.Clear(SKColors.Transparent);
        PaintSections(surface.Canvas, look);
        if (overview is { Low.Length: > 0 }) PaintWave(surface.Canvas, look, overview, waveTop);
        return surface.Snapshot();
    }

    private void PaintSections(SKCanvas canvas, SetSongStripLook look)
    {
        var song = look.Song;
        float height = (float)Math.Max(1, Math.Round(SectionLineHeight * look.Scale));
        float gap = (float)Math.Max(1, Math.Round(look.Scale));
        using var fill = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = false };
        foreach (var section in song.Sections)
        {
            float left = BarX(look, section.StartBar), right = BarX(look, section.StartBar + section.Bars) - gap;
            if (right <= left) continue;
            var colour = look.Palette.For(section.Kind);
            fill.Color = (section.Kind == DeckSectionKind.Section ? colour.WithOpacity(NeutralSectionOpacity) : colour).ToSk();
            canvas.DrawRect(left, 0, right - left, height, fill);
        }
    }

    private float BarX(SetSongStripLook look, int bar) => (float)Math.Round(
        _geometry.XOfBar(bar, look.Song.FirstDownbeatSec, look.Song.BarPeriodSec, look.Song.DurationSec, look.PixelWidth));

    /// <summary>The minimap draws its wave below a label row; with no sections and no backdrop that row stays empty and
    /// is left above the strip.</summary>
    private void PaintWave(SKCanvas canvas, SetSongStripLook look, SongOverview overview, int waveTop)
    {
        int labelRow = (int)Math.Round(MinimapMetrics.LabelRowHeight * look.Scale);
        using var wave = _minimap.Render(PeaksOf(overview), structure: null, look.Palette with { Backdrop = Colors.Transparent },
            look.Waveform, look.Style, look.PixelWidth, labelRow + look.PixelHeight - waveTop, look.Scale);
        if (wave is not null) canvas.DrawImage(wave, 0, waveTop - labelRow);
    }

    /// <summary>An overview holds only the bands; the outline a style may want is the loudest of them. A column's length
    /// in time is not used without sections.</summary>
    private WaveformPeaks PeaksOf(SongOverview overview)
    {
        var top = new float[overview.Low.Length];
        for (int i = 0; i < top.Length; i++) top[i] = Math.Max(overview.Low[i], Math.Max(overview.Mid[i], overview.High[i]));
        return new WaveformPeaks([.. top.Select(level => -level)], top, overview.Low, overview.Mid, overview.High, SamplesPerPeak: 1, SampleRate: 1);
    }
}
