using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Media;
using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.PhaseMeter;
using Sholto.Interface.MainUI.Tests.Tutorial;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.TestSupport;
using Xunit;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The phase meter drawn in a headless window wearing a theme, bound to its view model: the beat counters
/// either side of the gauge appear, in the theme's warning colour, only while the decks are on different beats of the bar.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class PhaseMeterCountersXamlTests
{
    private const int CounterWidth = 72;

    private readonly DataBus _bus = new(new ThrowingFailureSink());

    public PhaseMeterCountersXamlTests() => AvaloniaTestApp.EnsureStarted();

    private (TourTestWindow Window, PhaseMeterControl Meter, Color Warn) Build()
    {
        var vm = new PhaseMeterViewModel(_bus, Options.Create(new PhaseMeterDisplayOptions()));
        var meter = new PhaseMeterControl { Width = 360, Height = 28, DataContext = vm };
        meter.Bind(PhaseMeterControl.Deck1BeatInBarProperty, new Binding(nameof(vm.Deck1BeatInBar)));
        meter.Bind(PhaseMeterControl.Deck2BeatInBarProperty, new Binding(nameof(vm.Deck2BeatInBar)));
        meter.Bind(PhaseMeterControl.BarsOffProperty, new Binding(nameof(vm.BarsOff)));
        meter.Bind(PhaseMeterControl.HasOffsetProperty, new Binding(nameof(vm.HasOffset)));
        meter.Bind(PhaseMeterControl.OffsetBeatsProperty, new Binding(nameof(vm.OffsetBeats)));
        meter.Bind(PhaseMeterControl.OffsetMsProperty, new Binding(nameof(vm.OffsetMs)));
        var window = new TourTestWindow(360, 28, meter);
        meter.Bind(PhaseMeterControl.WarnBrushProperty, meter.GetResourceObservable("SholtoStatusWarn"));
        meter.Bind(PhaseMeterControl.ErrorBrushProperty, meter.GetResourceObservable("SholtoStatusError"));
        meter.Bind(PhaseMeterControl.OkBrushProperty, meter.GetResourceObservable("SholtoStatusOk"));
        meter.Bind(PhaseMeterControl.TrackBrushProperty, meter.GetResourceObservable("SholtoBorder"));
        meter.Bind(PhaseMeterControl.TickBrushProperty, meter.GetResourceObservable("SholtoTextMuted"));
        var warn = ((ISolidColorBrush)window.Window.FindResource("SholtoStatusWarn")!).Color;
        return (window, meter, warn);
    }

    private void Play(int beats, double offsetBeats, bool bothPlaying = true)
    {
        for (int i = 0; i < beats; i++)
        {
            int beat1 = i % 4 + 1;
            int beat2 = ((beat1 - 1 - (int)Math.Round(offsetBeats)) % 4 + 4) % 4 + 1;
            _bus.Publish(new PhaseMeterFrame(beat1, 4, beat2, 4, true, offsetBeats, offsetBeats * 468.75, 2, false, bothPlaying));
        }
    }

    [Fact]
    public void Same_beat_draws_no_counters()
    {
        var (window, meter, warn) = Build();
        try
        {
            Play(8, 0.0);
            window.Settle();
            Assert.False(meter.BarsOff);
            Assert.Equal(0, CounterPixels(window.Window, warn));
        }
        finally { window.Close(); }
    }

    [Fact]
    public void Different_beats_draw_both_counters_in_the_warning_colour()
    {
        var (window, meter, warn) = Build();
        try
        {
            Play(8, 1.0);
            window.Settle();
            Assert.True(meter.BarsOff);
            Assert.Equal(warn, ((ISolidColorBrush)meter.WarnBrush!).Color);
            Assert.True(CounterPixels(window.Window, warn, left: true) > 100, "deck 1's counter is not drawn in the warning colour");
            Assert.True(CounterPixels(window.Window, warn, left: false) > 100, "deck 2's counter is not drawn in the warning colour");
        }
        finally { window.Close(); }
    }

    [Fact]
    public void One_deck_stopped_draws_no_counters()
    {
        var (window, meter, warn) = Build();
        try
        {
            Play(8, 1.0);
            Play(4, 1.0, bothPlaying: false);
            window.Settle();
            Assert.False(meter.BarsOff);
            Assert.Equal(0, CounterPixels(window.Window, warn));
        }
        finally { window.Close(); }
    }

    /// <summary>Pixels of <paramref name="colour"/> in one counter's strip (or both when <paramref name="left"/> is null).</summary>
    private int CounterPixels(Window window, Color colour, bool? left = null)
    {
        using var frame = window.CaptureRenderedFrame()!;
        using var buffer = frame.Lock();
        var bytes = new byte[buffer.RowBytes * buffer.Size.Height];
        Marshal.Copy(buffer.Address, bytes, 0, bytes.Length);
        var (r, b) = frame.Format == Avalonia.Platform.PixelFormat.Bgra8888 ? (2, 0) : (0, 2);
        int width = buffer.Size.Width, count = 0;
        for (int y = 0; y < buffer.Size.Height; y++)
        for (int x = 0; x < width; x++)
        {
            bool inLeft = x < CounterWidth, inRight = x >= width - CounterWidth;
            if (left is true ? !inLeft : left is false ? !inRight : !(inLeft || inRight)) continue;
            int i = y * buffer.RowBytes + x * 4;
            if (Near(bytes[i + r], colour.R) && Near(bytes[i + 1], colour.G) && Near(bytes[i + b], colour.B)) count++;
        }
        return count;
    }

    private bool Near(byte a, byte b) => Math.Abs(a - b) <= 2;
}
