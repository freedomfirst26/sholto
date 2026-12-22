using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Tests.WaveformStyles;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Tests.PixelReading;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The coming mix on the minimap: a bracket in the transition colour from the phrase line to the window's end,
/// a single line when the two are equal, nothing when no line is set.</summary>
public sealed class MinimapTransitionTests
{
    private const int W = 600;
    private readonly System.Collections.Concurrent.BlockingCollection<Action> _posts = new();
    private readonly MinimapPalette _palette;
    private readonly WaveformPalette _wave;
    private readonly double _secs = 2000 * 512 / 48000.0;   // 21.33 s over 600 px

    public MinimapTransitionTests()
    {
        AvaloniaTestApp.EnsureStarted();
        var theme = new ThemeStackFactory(new RecordingLogFactory()).Build().Context.Current;
        _palette = theme.Minimap;
        _wave = theme.Waveform;
    }

    private (RenderTargetBitmap Bitmap, int Height) Render(double? lineSec, double? endSec)
    {
        var styles = new WaveformStylesFactory(Options.Create(new WaveformStyleOptions())).Create();
        var c = new MinimapControl
        {
            Post = _posts.Add, ScaleOverride = 1, Peaks = new TestWaveformPeaks().Create(2000),
            Palette = _palette, WaveformPalette = _wave, StyleStrategy = styles.Default,
            TransitionLineSec = lineSec, TransitionEndSec = endSec,
        };
        c.Measure(new Size(W, 100));
        c.Arrange(new Rect(0, 0, W, c.DesiredSize.Height));
        c.EnsureBaked();
        while (c.BakeInFlight)
        {
            Assert.True(_posts.TryTake(out var work, 10_000), "a bake never posted its result");
            work();
        }
        int h = (int)c.Bounds.Height;
        var rtb = new RenderTargetBitmap(new PixelSize(W, h));
        using (var ctx = rtb.CreateDrawingContext()) c.Render(ctx);
        return (rtb, h);
    }

    private Color Opaque(Color c) => Color.FromRgb(c.R, c.G, c.B);

    private double Sec(int x) => x * _secs / W;

    [Fact]
    public void Minimap_draws_the_bracket()
    {
        var (plain, h) = Render(null, null);
        var (rtb, _) = Render(Sec(400), Sec(500));
        var colour = Opaque(_palette.Transition);

        Assert.Equal(colour, rtb.At(400, h / 2));      // left edge
        Assert.Equal(colour, rtb.At(499, h / 2));      // right edge
        Assert.Equal(colour, rtb.At(450, 0));          // top bar
        Assert.Equal(colour, rtb.At(450, h - 1));      // bottom bar
        Assert.NotEqual(plain.At(450, h / 2), rtb.At(450, h / 2));   // tinted inside
        Assert.Equal(plain.At(520, h / 2), rtb.At(520, h / 2));      // untouched after the end
        Assert.Equal(plain.At(380, h / 2), rtb.At(380, h / 2));      // and before the line
    }

    [Fact]
    public void Equal_line_and_end_draw_a_single_line()
    {
        var (plain, h) = Render(null, null);
        var (rtb, _) = Render(Sec(400), Sec(400));

        Assert.Equal(Opaque(_palette.Transition), rtb.At(400, h / 2));
        Assert.Equal(plain.At(410, 0), rtb.At(410, 0));
    }

    [Fact]
    public void No_line_draws_nothing()
    {
        var (plain, h) = Render(null, null);
        var (rtb, _) = Render(null, Sec(500));

        for (int x = 0; x < W; x += 25) Assert.Equal(plain.At(x, h / 2), rtb.At(x, h / 2));
    }
}
