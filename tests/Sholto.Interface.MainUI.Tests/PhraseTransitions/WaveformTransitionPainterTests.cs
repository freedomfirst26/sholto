using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Controls.PhraseTransitions;
using Sholto.Interface.MainUI.Tests.WaveformStyles;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The phrase transition on a deck's waveform, rendered headless through the real control: the line in the
/// transition colour, the tint over the window, the countdown badge while queued, and nothing for the quiet stages.</summary>
public sealed class WaveformTransitionPainterTests
{
    private const int W = 600, H = 100;
    // 2000 peaks of 512 samples at 48 kHz; with no bake one logical pixel shows one peak, so x = sec / Spp - centre + W / 2.
    private const double Spp = 512 / 48000.0;
    private const double PlayPosition = 0.5;          // centre peak 1000, at x = 300
    private const double LineSec = 1100 * Spp;        // x = 400
    private const double EndSec = 1200 * Spp;         // x = 500

    private readonly WaveformPalette _palette;

    public WaveformTransitionPainterTests()
    {
        AvaloniaTestApp.EnsureStarted();
        _palette = new ThemeStackFactory(new RecordingLogFactory()).Build().Context.Current.Waveform;
    }

    private RenderTargetBitmap Render(WaveformTransitionWindow? window)
    {
        var c = new WaveformControl
        {
            Palette = _palette, GridPeaks = new TestWaveformPeaks().Create(2000), PlayPosition = PlayPosition,
            TransitionWindow = window,
        };
        c.Measure(new Size(W, H));
        c.Arrange(new Rect(0, 0, W, H));
        var rtb = new RenderTargetBitmap(new PixelSize(W, H));
        using (var ctx = rtb.CreateDrawingContext()) c.Render(ctx);
        return rtb;
    }

    private Color At(RenderTargetBitmap rtb, int x, int y)
    {
        var native = System.Runtime.InteropServices.Marshal.AllocHGlobal(4);
        try
        {
            rtb.CopyPixels(new PixelRect(x, y, 1, 1), native, 4, 4);
            var px = new byte[4];
            System.Runtime.InteropServices.Marshal.Copy(native, px, 0, 4);
            return Color.FromRgb(px[2], px[1], px[0]);   // BGRA
        }
        finally { System.Runtime.InteropServices.Marshal.FreeHGlobal(native); }
    }

    private byte[] Pixels(RenderTargetBitmap rtb)
    {
        var bytes = new byte[W * H * 4];
        var native = System.Runtime.InteropServices.Marshal.AllocHGlobal(bytes.Length);
        try
        {
            rtb.CopyPixels(new PixelRect(0, 0, W, H), native, bytes.Length, W * 4);
            System.Runtime.InteropServices.Marshal.Copy(native, bytes, 0, bytes.Length);
            return bytes;
        }
        finally { System.Runtime.InteropServices.Marshal.FreeHGlobal(native); }
    }

    private Color Opaque(Color c) => Color.FromRgb(c.R, c.G, c.B);

    [Fact]
    public void Armed_window_draws_the_line_in_the_transition_colour()
    {
        var rtb = Render(new WaveformTransitionWindow(TransitionStage.Armed, LineSec, LineSec, 8, 0, IsOutgoing: true));

        Assert.Equal(Opaque(_palette.Transition), At(rtb, 400, H / 2));
        Assert.NotEqual(Opaque(_palette.Transition), At(rtb, 410, H / 2));
    }

    [Fact]
    public void Window_tints_from_line_to_end()
    {
        var plain = Render(null);
        var rtb = Render(new WaveformTransitionWindow(TransitionStage.Running, LineSec, EndSec, 8, 0, IsOutgoing: false));

        Assert.NotEqual(At(plain, 450, H / 2), At(rtb, 450, H / 2));   // inside the window
        Assert.Equal(At(plain, 520, H / 2), At(rtb, 520, H / 2));      // after its end
        Assert.Equal(At(plain, 350, H / 2), At(rtb, 350, H / 2));      // before the line
        Assert.Equal(Opaque(_palette.Transition), At(rtb, 400, H / 2));
    }

    [Fact]
    public void Armed_shows_the_countdown_badge_beside_the_line()
    {
        var plain = Render(null);
        var outgoing = Render(new WaveformTransitionWindow(TransitionStage.Armed, LineSec, LineSec, 8, 0, IsOutgoing: true));
        var incoming = Render(new WaveformTransitionWindow(TransitionStage.PreRoll, LineSec, LineSec, 1, 3, IsOutgoing: false));

        Assert.Equal(Opaque(_palette.Transition), At(outgoing, 393, 1));      // badge on the top edge, left of the line
        Assert.Equal(At(plain, 393, H - 2), At(outgoing, 393, H - 2));
        Assert.Equal(Opaque(_palette.Transition), At(incoming, 393, H - 1));  // the incoming deck's on the bottom edge
        Assert.Equal(At(plain, 393, 1), At(incoming, 393, 1));
    }

    [Fact]
    public void Running_draws_no_countdown()
    {
        var plain = Render(null);
        var rtb = Render(new WaveformTransitionWindow(TransitionStage.Running, LineSec, LineSec, 8, 0, IsOutgoing: true));

        Assert.Equal(At(plain, 393, 1), At(rtb, 393, 1));
        Assert.Equal(Opaque(_palette.Transition), At(rtb, 400, H / 2));
    }

    [Theory]
    [InlineData(TransitionStage.Idle)]
    [InlineData(TransitionStage.Done)]
    [InlineData(TransitionStage.Cancelled)]
    [InlineData(TransitionStage.Refused)]
    public void Idle_draws_nothing(TransitionStage stage)
    {
        var plain = Pixels(Render(null));
        var rtb = Pixels(Render(new WaveformTransitionWindow(stage, LineSec, EndSec, 8, 2, IsOutgoing: true)));

        Assert.Equal(plain, rtb);
    }
}
