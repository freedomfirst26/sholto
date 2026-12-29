using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using SkiaSharp;
using Sholto.Data.Analysis;
using Sholto.Data.Appearance;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Surface;
using Sholto.Interface.MainUI.Capture;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Tests.HeadlessWindows;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Capture;

/// <summary>The picture of the real main window, drawn by the real compositor in a headless window.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public sealed class MainWindowCaptureTests
{
    private const int Columns = 20_000;

    [Fact]
    public async Task The_picture_is_a_png_of_the_windows_size_with_both_waveforms_in_it()
    {
        var rig = await TrackListDragRig.CreateAsync();
        rig.Window.Show();
        try
        {
            for (var deck = 0; deck < 2; deck++) Load(rig, deck);
            using var picture = await UntilAsync(rig.Window, shot => Waveforms(rig.Window).All(area => Drawn(shot, area) > 0.1));

            Assert.Equal((int)rig.Window.ClientSize.Width, picture.Width);
            Assert.Equal((int)rig.Window.ClientSize.Height, picture.Height);
            Assert.Equal(2, Waveforms(rig.Window).Count());
            foreach (var area in Waveforms(rig.Window)) Assert.True(Drawn(picture, area) > 0.1, "a waveform is blank");
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task An_open_panel_is_in_the_picture()
    {
        var rig = await TrackListDragRig.CreateAsync();
        rig.Window.Show();
        try
        {
            using var before = await CaptureAsync(rig.Window);
            rig.Vm.Settings.Open();
            using var open = await CaptureAsync(rig.Window);
            var panel = rig.Window.GetVisualDescendants().OfType<SettingsOverlay>().Single();

            var area = Area(panel, rig.Window);
            Assert.True(area is { Width: > 100, Height: > 50 }, $"the panel is {area}");
            Assert.True(Differs(before, open, area) > 0.5, "the open panel is not in the picture");
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task Without_a_shown_window_there_is_no_picture()
    {
        var rig = await TrackListDragRig.CreateAsync();

        Assert.Null(await new MainWindowCapture(() => null).Handle(default));
        Assert.Null(await new MainWindowCapture(() => rig.Window).Handle(default));
    }

    private void Load(TrackListDragRig rig, int deck)
    {
        float[] Fill(float value) => [.. Enumerable.Repeat(value, Columns)];
        var peaks = new WaveformPeaks(Fill(-0.8f), Fill(0.8f), Fill(0.7f), Fill(0.5f), Fill(0.3f), SamplesPerPeak: 1024, SampleRate: 48000);
        rig.Library.Bus.Publish(new DeckContentChanged(deck, new DeckTrack("/music/a.mp3", "Alpha", "Zed", TimeSpan.FromMinutes(7)),
            DeckLoadState.Loaded, true, new DeckAnalysis(peaks, 128, [], [], null, false, null)));
    }

    private IEnumerable<PixelRect> Waveforms(Window window) =>
        window.GetVisualDescendants().OfType<WaveformControl>().Where(w => w.IsEffectivelyVisible).Select(w => Area(w, window));

    private PixelRect Area(Visual visual, Window window) =>
        PixelRect.FromRect(new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(window)!.Value), 1)
            .Intersect(new PixelRect(0, 0, (int)window.ClientSize.Width, (int)window.ClientSize.Height));

    /// <summary>The share of the area that is not its commonest colour: near 0 for a lane with only lines on it.</summary>
    private double Drawn(SKBitmap picture, PixelRect area)
    {
        // The right half of a lane: a track at its start has nothing left of the playhead.
        var pixels = Pixels(area.WithX(area.Center.X + 4).WithWidth(area.Width / 2 - 4)).Select(at => picture.GetPixel(at.X, at.Y)).ToList();
        return 1 - (double)pixels.CountBy(colour => colour).Max(group => group.Value) / pixels.Count;
    }

    private double Differs(SKBitmap one, SKBitmap other, PixelRect area) =>
        Pixels(area).Average(at => one.GetPixel(at.X, at.Y) == other.GetPixel(at.X, at.Y) ? 0.0 : 1.0);

    private IEnumerable<PixelPoint> Pixels(PixelRect area) =>
        from y in Enumerable.Range(area.Y, area.Height) from x in Enumerable.Range(area.X, area.Width) select new PixelPoint(x, y);

    /// <summary>Waveforms are baked in the background: pictures are taken until one passes, or the last one is returned.</summary>
    private async Task<SKBitmap> UntilAsync(Window window, Func<SKBitmap, bool> passes)
    {
        var waited = Stopwatch.StartNew();
        while (true)
        {
            var picture = await CaptureAsync(window);
            if (passes(picture) || waited.Elapsed > TimeSpan.FromSeconds(10)) return picture;
            picture.Dispose();
        }
    }

    private async Task<SKBitmap> CaptureAsync(Window window)
    {
        window.Settle();
        var taking = new MainWindowCapture(() => window).Handle(new CaptureMainWindow());
        // No render loop runs by itself here: settling ticks it, and the pause lets the capture carry on on this thread.
        var waited = Stopwatch.StartNew();
        while (!taking.IsCompleted && waited.Elapsed < TimeSpan.FromSeconds(10))
        {
            window.Settle();
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }
        Assert.True(taking.IsCompletedSuccessfully, $"the capture is {taking.Status}: {taking.Exception}");
        var picture = taking.Result!;
        var bitmap = SKBitmap.Decode(picture.Png.Span);
        Assert.Equal((picture.Width, picture.Height), (bitmap.Width, bitmap.Height));
        return bitmap;
    }
}
