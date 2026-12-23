using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Sholto.Data.Messaging;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.PhraseTransitions;
using Sholto.Interface.MainUI.Tests.Tutorial;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The chip as XAML, in a headless window wearing a theme: one picture per stage, drawn in the transition
/// colour, the tooltip carrying the words.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TransitionChipXamlTests
{
    public TransitionChipXamlTests() => AvaloniaTestApp.EnsureStarted();

    [Theory]
    [InlineData(TransitionStage.Armed, 8, 0, "ClockGlyph")]
    [InlineData(TransitionStage.PreRoll, 1, 2, "Cells")]
    [InlineData(TransitionStage.Running, 0, 0, "MixGlyph")]
    [InlineData(TransitionStage.Refused, 0, 0, "RefusedGlyph")]
    public void View_renders_each_glyph(TransitionStage stage, int bars, int beats, string shown)
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var chip = new TransitionChip { DataContext = new TransitionChipViewModelFactory(bus).Create() };
        var window = new TourTestWindow(120, 40, chip);
        try
        {
            bus.Publish(new TransitionChanged(stage, 0, 1, 16, 32, 0, bars, beats, true,
                stage == TransitionStage.Refused ? TransitionRefusal.NoPhrases : TransitionRefusal.None));
            window.Settle();

            Assert.True(chip.FindControl<Border>("Chip")!.IsEffectivelyVisible);
            foreach (var name in new[] { "ClockGlyph", "Cells", "MixGlyph", "RefusedGlyph" })
                Assert.Equal(name == shown, chip.FindControl<Control>(name)!.IsVisible);
            Assert.True(chip.FindControl<Control>(shown)!.Bounds.Width > 0);
            var transition = (ISolidColorBrush)window.Window.FindResource("SholtoTransition")!;
            Assert.True(PixelsOf(window.Window, transition.Color) > 20, "the picture is not drawn in the transition colour");
            Assert.Equal(transition.Color, ((ISolidColorBrush)chip.FindControl<Border>("Chip")!.BorderBrush!).Color);
            Assert.False(string.IsNullOrEmpty(ToolTip.GetTip(chip.FindControl<Border>("Chip")!) as string));
        }
        finally { window.Close(); }
    }

    [Fact]
    public void The_last_bar_lights_the_beats_left()
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var chip = new TransitionChip { DataContext = new TransitionChipViewModelFactory(bus).Create() };
        var window = new TourTestWindow(120, 40, chip);
        try
        {
            bus.Publish(new TransitionChanged(TransitionStage.PreRoll, 0, 1, 16, 32, 0, 1, 2, true, TransitionRefusal.None));
            window.Settle();

            var lit = chip.FindControl<StackPanel>("Cells")!.Children.OfType<Rectangle>().Select(r => r.Classes.Contains("lit"));
            Assert.Equal([true, true, false, false], lit);
            Assert.Equal("1", chip.FindControl<TextBlock>("Digit")!.Text);
        }
        finally { window.Close(); }
    }

    private int PixelsOf(Window window, Color colour)
    {
        using var frame = window.CaptureRenderedFrame()!;
        using var buffer = frame.Lock();
        var bytes = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, bytes, 0, bytes.Length);
        var bgra = frame.Format == Avalonia.Platform.PixelFormat.Bgra8888;
        var (r, b) = bgra ? (2, 0) : (0, 2);
        var count = 0;
        for (var i = 0; i + 3 < bytes.Length; i += 4)
            if (Near(bytes[i + r], colour.R) && Near(bytes[i + 1], colour.G) && Near(bytes[i + b], colour.B)) count++;
        return count;
    }

    private bool Near(byte a, byte b) => Math.Abs(a - b) <= 2;

    [Fact]
    public void Idle_hides_the_chip()
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var chip = new TransitionChip { DataContext = new TransitionChipViewModelFactory(bus).Create() };
        var window = new TourTestWindow(120, 40, chip);
        try { Assert.False(chip.FindControl<Border>("Chip")!.IsVisible); }
        finally { window.Close(); }
    }
}
