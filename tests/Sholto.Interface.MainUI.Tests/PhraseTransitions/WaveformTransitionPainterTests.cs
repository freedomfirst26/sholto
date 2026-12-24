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

        Assert.Equal(Opaque(_palette.Transition), rtb.At(400, H / 2));
        Assert.NotEqual(Opaque(_palette.Transition), rtb.At(410, H / 2));
    }

    [Fact]
    public void Window_tints_from_line_to_end()
    {
        var plain = Render(null);
        var rtb = Render(new WaveformTransitionWindow(TransitionStage.Running, LineSec, EndSec, 8, 0, IsOutgoing: false));

        Assert.NotEqual(plain.At(450, H / 2), rtb.At(450, H / 2));   // inside the window
        Assert.Equal(plain.At(520, H / 2), rtb.At(520, H / 2));      // after its end
        Assert.Equal(plain.At(350, H / 2), rtb.At(350, H / 2));      // before the line
        Assert.Equal(Opaque(_palette.Transition), rtb.At(400, H / 2));
    }

    [Fact]
    public void Armed_shows_the_countdown_badge_beside_the_line()
    {
        var plain = Render(null);
        var outgoing = Render(new WaveformTransitionWindow(TransitionStage.Armed, LineSec, LineSec, 8, 0, IsOutgoing: true));
        var incoming = Render(new WaveformTransitionWindow(TransitionStage.PreRoll, LineSec, LineSec, 1, 3, IsOutgoing: false));

        Assert.Equal(Opaque(_palette.Transition), outgoing.At(393, 1));      // badge on the top edge, left of the line
        Assert.Equal(plain.At(393, H - 2), outgoing.At(393, H - 2));
        Assert.Equal(Opaque(_palette.Transition), incoming.At(393, H - 1));  // the incoming deck's on the bottom edge
        Assert.Equal(plain.At(393, 1), incoming.At(393, 1));
    }

    [Fact]
    public void Running_draws_no_countdown()
    {
        var plain = Render(null);
        var rtb = Render(new WaveformTransitionWindow(TransitionStage.Running, LineSec, LineSec, 8, 0, IsOutgoing: true));

        Assert.Equal(plain.At(393, 1), rtb.At(393, 1));
        Assert.Equal(Opaque(_palette.Transition), rtb.At(400, H / 2));
    }

    // The middle of bar k of a blend from the line (x = 400) to its end (x = 500).
    private const int Bars = 8;
    private double BarX(int k) => 400 + (k + 0.5) * 100.0 / Bars;

    // The waveform is H high; a level line keeps 6 px clear of each edge.
    private int LevelY(double level) => (int)Math.Round(6 + (H - 12) * (1 - level));

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Running_blend_draws_eight_steps(int outgoingDeck)
    {
        var rtb = Render(new WaveformTransitionWindow(TransitionStage.Running, LineSec, EndSec, 8, 0, IsOutgoing: true,
            TransitionShape.Blend, Bars, outgoingDeck));
        var (outColour, inColour) = outgoingDeck == 0 ? (_palette.Deck1, _palette.Deck2) : (_palette.Deck2, _palette.Deck1);

        for (int k = 0; k < Bars; k++)
        {
            double position = (k + 1.0) / (Bars + 1);
            Assert.Equal(Opaque(outColour), rtb.At((int)BarX(k), LevelY(1 - position)));
            Assert.Equal(Opaque(inColour), rtb.At((int)BarX(k), LevelY(position)));
        }
    }

    [Theory]
    [InlineData(TransitionStage.Armed, TransitionShape.Blend, 8)]
    [InlineData(TransitionStage.Running, TransitionShape.Cut, 0)]
    public void Queued_draws_no_level_lines(TransitionStage stage, TransitionShape shape, int bars)
    {
        var without = Pixels(Render(new WaveformTransitionWindow(stage, LineSec, EndSec, 8, 0, true)));
        var with = Pixels(Render(new WaveformTransitionWindow(stage, LineSec, EndSec, 8, 0, true, shape, bars)));

        Assert.Equal(without, with);
    }

    [Fact]
    public void Cut_draws_one_line()
    {
        var plain = Render(null);
        var rtb = Render(new WaveformTransitionWindow(TransitionStage.Running, LineSec, LineSec, 0, 0, IsOutgoing: true, TransitionShape.Cut));

        Assert.Equal(Opaque(_palette.Transition), rtb.At(400, H / 2));
        for (int x = 404; x < 600; x += 5) Assert.Equal(plain.At(x, H / 2), rtb.At(x, H / 2));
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
