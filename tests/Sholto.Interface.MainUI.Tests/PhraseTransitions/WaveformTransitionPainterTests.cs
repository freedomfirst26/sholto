using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Controls.PhraseTransitions;
using Sholto.Interface.MainUI.Tests.WaveformStyles;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Tests.PixelReading;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The phrase transition on a deck's waveform, rendered headless through the real control: the IN and
/// OUT markers in the transition colour with their badges, the tint between them, and nothing for the quiet stages.</summary>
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

    [Theory]
    [InlineData(TransitionStage.Armed)]
    [InlineData(TransitionStage.Running)]
    public void Both_markers_are_lines_in_the_transition_colour(TransitionStage stage)
    {
        var rtb = Render(new WaveformTransitionWindow(stage, LineSec, EndSec, 8, 0, IsOutgoing: true));

        Assert.Equal(Opaque(_palette.Transition), rtb.At(400, H / 2));
        Assert.Equal(Opaque(_palette.Transition), rtb.At(500, H / 2));
        Assert.NotEqual(Opaque(_palette.Transition), rtb.At(410, H / 2));
    }

    [Fact]
    public void The_window_is_tinted_between_the_markers_only()
    {
        var plain = Render(null);
        var rtb = Render(new WaveformTransitionWindow(TransitionStage.Running, LineSec, EndSec, 8, 0, IsOutgoing: false));

        Assert.NotEqual(plain.At(450, H / 2), rtb.At(450, H / 2));
        Assert.Equal(plain.At(520, H / 2), rtb.At(520, H / 2));
        Assert.Equal(plain.At(350, H / 2), rtb.At(350, H / 2));
    }

    [Fact]
    public void Each_marker_has_its_badge_left_of_it_on_the_decks_own_edge()
    {
        var plain = Render(null);
        var outgoing = Render(new WaveformTransitionWindow(TransitionStage.Armed, LineSec, EndSec, 8, 0, IsOutgoing: true));
        var incoming = Render(new WaveformTransitionWindow(TransitionStage.PreRoll, LineSec, EndSec, 1, 3, IsOutgoing: false));

        foreach (int x in new[] { 393, 493 })
        {
            Assert.Equal(Opaque(_palette.Transition), outgoing.At(x, 1));
            Assert.NotEqual(Opaque(_palette.Transition), outgoing.At(x, H - 2));
            Assert.Equal(Opaque(_palette.Transition), incoming.At(x, H - 1));
            Assert.NotEqual(Opaque(_palette.Transition), incoming.At(x, 1));
        }
        Assert.Equal(plain.At(393, H - 2), outgoing.At(393, H - 2));
    }

    [Fact]
    public void The_count_is_on_IN_while_queued_and_on_OUT_while_mixing()
    {
        var queued = Render(new WaveformTransitionWindow(TransitionStage.Armed, LineSec, EndSec, 12, 0, IsOutgoing: true));
        var mixing = Render(new WaveformTransitionWindow(TransitionStage.Running, LineSec, EndSec, 12, 0, IsOutgoing: true));

        // A badge with a count is wider than one with the name alone.
        Assert.True(BadgeWidth(queued, 396) > BadgeWidth(mixing, 396), "IN carries no count while queued");
        Assert.True(BadgeWidth(mixing, 496) > BadgeWidth(queued, 496), "OUT carries no count while mixing");
    }

    // How far the badge's top edge runs left from its right end.
    private int BadgeWidth(RenderTargetBitmap rtb, int right)
    {
        int x = right - 2;
        while (x > 0 && rtb.At(x, 0) == Opaque(_palette.Transition)) x--;
        return right - x;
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
