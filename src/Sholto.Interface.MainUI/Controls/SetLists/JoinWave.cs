using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Sholto.Data.Appearance;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Controls.Minimap;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <summary>One song's waveform in an open join: the whole song in the deck's waveform style, painted once off the UI
/// thread by the minimap's renderer, from which any stretch of bars is drawn. Calls <paramref name="changed"/> on the UI
/// thread when a new picture is there. UI thread only.</summary>
public sealed class JoinWave(IMinimapRenderer renderer, Action changed)
{
    private const int NominalSampleRate = 48000;   // the renderer wants a time scale; nothing drawn here depends on it

    private readonly IMinimapRenderer _renderer = renderer;
    private readonly Action _changed = changed;
    private Request? _wanted;
    private WriteableBitmap? _picture;

    private sealed record Request(SongOverview Wave, MinimapPalette Palette, WaveformPalette Colours, IWaveformStyleStrategy Style, int Rows);

    /// <summary>Asks for the picture <paramref name="rows"/> device pixels high, unless it is the one there or on its way.
    /// Another song's picture is dropped at once.</summary>
    public void Want(SongOverview? wave, MinimapPalette palette, WaveformPalette? colours, IWaveformStyleStrategy? style, int rows)
    {
        if (wave is null || wave.Low.Length == 0 || colours is null || style is null || rows <= 0)
        {
            (_wanted, _picture) = (null, null);
            return;
        }
        var request = new Request(wave, palette, colours, style, rows);
        if (request == _wanted) return;
        if (_wanted?.Wave != wave) _picture = null;
        _wanted = request;
        _ = Task.Run(() =>
        {
            var picture = Paint(request);
            Dispatcher.UIThread.Post(() =>
            {
                if (_wanted != request) return;   // a newer one is on its way
                _picture = picture;
                _changed();
            });
        });
    }

    /// <summary>Draws <paramref name="bars"/> bars of <paramref name="song"/> from <paramref name="firstBar"/> over
    /// <paramref name="area"/>; what lies outside the song stays empty.</summary>
    public void Draw(DrawingContext context, SongProfile song, int firstBar, int bars, Rect area)
    {
        if (_picture is not { } picture) return;
        double columnsPerSec = picture.PixelSize.Width / song.DurationSec;
        double left = (song.FirstDownbeatSec + firstBar * song.BarPeriodSec) * columnsPerSec;
        double width = bars * song.BarPeriodSec * columnsPerSec;
        double start = Math.Max(0, left), end = Math.Min(picture.PixelSize.Width, left + width);
        if (end <= start) return;
        double scale = area.Width / width;
        // The renderer's label row is above the wave; it stays out.
        int top = picture.PixelSize.Height - _wanted!.Rows;
        context.DrawImage(picture, new Rect(start, Math.Max(0, top), end - start, picture.PixelSize.Height - Math.Max(0, top)),
            new Rect(area.X + (start - left) * scale, area.Y, (end - start) * scale, area.Height));
    }

    private WriteableBitmap? Paint(Request request)
    {
        var (low, mid, high) = request.Wave;
        int columns = low.Length;
        var max = new float[columns];
        for (int i = 0; i < columns; i++) max[i] = Math.Max(low[i], Math.Max(mid[i], high[i]));
        var peaks = new WaveformPeaks([.. max.Select(level => -level)], max, low, mid, high, NominalSampleRate, NominalSampleRate);
        try
        {
            using var image = _renderer.Render(peaks, null, request.Palette, request.Colours, request.Style, columns,
                request.Rows + (int)Math.Round(MinimapMetrics.LabelRowHeight), 1);
            return image?.ToBitmap();
        }
        catch (Exception)
        {
            return null;   // a style that cannot draw these peaks leaves the backdrop, as on the decks
        }
    }
}
