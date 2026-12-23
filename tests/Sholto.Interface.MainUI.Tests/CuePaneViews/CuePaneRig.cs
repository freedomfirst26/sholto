using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Microsoft.Extensions.Options;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Tests.Tutorial;
using Sholto.Interface.MainUI.ViewModels.CuePane;
using Sholto.Interface.MainUI.ViewModels.Memory;
using CuePaneView = Sholto.Interface.MainUI.Views.CuePane;

namespace Sholto.Interface.MainUI.Tests.CuePaneViews;

/// <summary>The hot-cue pane in a headless window the size of a deck's waveform area, over a stand-in waveform that
/// counts the presses reaching it. A track is loaded; the pane is put back to closed if its cues opened it.</summary>
internal sealed class CuePaneRig
{
    public const double Width = 600, Height = 218;

    private readonly TourTestWindow _window;
    private readonly DataBus _bus = new(new ThrowingFailureSink());

    public CuePaneRig(int cues, bool reducedMotion = true, CuePaneOptions? options = null, MemoryPoint[]? memory = null)
    {
        AvaloniaTestApp.EnsureStarted();
        Vm = new CuePaneViewModel(new CueDeckCardViewModel(0, _bus, _bus, new BarBeatFormatter()), new MemoryListViewModel(new MemoryCommands(0, _bus), new BarBeatFormatter()),
            Options.Create(options ?? new CuePaneOptions()), new FixedMotionPreference(reducedMotion));
        View = new CuePaneView { DataContext = Vm };
        var waveform = new Border { Background = Brushes.Black };
        waveform.PointerPressed += (_, _) => WaveformPresses++;
        _window = new TourTestWindow(Width, Height, new Panel { Children = { waveform, View } });
        _bus.Publish(new DeckContentChanged(0, new DeckTrack("/a.mp3", "T", "A", TimeSpan.FromMinutes(5)), DeckLoadState.Loaded, true, null));
        SetGrid(0, 2.0);   // 120 BPM
        Vm.Memory.SetPoints(memory ?? []);
        _bus.Publish(new DeckHotCuesChanged(0, [.. Enumerable.Range(0, cues).Select(i => new HotCue(i, 10 * i, (CueColour)i, $"Cue {i + 1}"))]));
        (OpenedOnLoad, OpenedOnMemory) = (Vm.IsOpen, Vm.IsMemorySide);
        Vm.Close();
        Settle();
    }

    /// <summary>A new grid from the App, given to both sides as the deck does.</summary>
    public void SetGrid(double firstDownbeatSec, double barPeriodSec)
    {
        _bus.Publish(new DeckSectionsChanged(0, [], new DeckPhraseGrid(0, 8), firstDownbeatSec, barPeriodSec, 150));
        Vm.Memory.SetGrid(firstDownbeatSec, barPeriodSec);
    }

    /// <summary>Replaces the deck's hot cues.</summary>
    public void SetHotCues(params HotCue[] cues)
    {
        _bus.Publish(new DeckHotCuesChanged(0, cues));
        Settle();
    }

    public bool OpenedOnLoad { get; }
    public bool OpenedOnMemory { get; }
    public DataBus Bus => _bus;
    public int WaveformPresses { get; private set; }
    public CuePaneViewModel Vm { get; }
    public CuePaneView View { get; }
    public Window Window => _window.Window;
    public Button Tab => View.FindControl<Button>("Tab")!;
    public Border Card => View.FindControl<Border>("Card")!;
    public string? Count => View.FindControl<TextBlock>("Count")!.Text;
    public IReadOnlyList<CueFlag> Flags => [.. View.GetVisualDescendants().OfType<CueFlag>()];

    /// <summary>How many pixels of the card show at the deck's right edge.</summary>
    public double CardShown => Width - Card.TranslatePoint(new Point(0, 0), Window)!.Value.X;

    /// <summary>The visible face of a flag (its outline or its colour), in window coordinates.</summary>
    public Rect Face(CueFlag flag)
    {
        var face = flag.Children.First(c => c is not TextBlock && c.IsVisible);
        return new Rect(face.TranslatePoint(new Point(0, 0), Window)!.Value, face.Bounds.Size);
    }

    /// <summary>The colour on screen at a point of the window.</summary>
    public Color PixelAt(double x, double y)
    {
        Settle();
        using var frame = Window.CaptureRenderedFrame()!;
        using var buffer = frame.Lock();
        var pixel = new byte[4];
        Marshal.Copy(buffer.Address + (int)y * buffer.RowBytes + (int)x * 4, pixel, 0, 4);
        return frame.Format == Avalonia.Platform.PixelFormat.Bgra8888
            ? Color.FromRgb(pixel[2], pixel[1], pixel[0]) : Color.FromRgb(pixel[0], pixel[1], pixel[2]);
    }

    public void Settle() => _window.Settle();
    public void Save(string name) => _window.Save(name).Dispose();
    public void Move(double x, double y) { Window.MouseMove(new Point(x, y)); Settle(); }

    public void Click(double x, double y)
    {
        Window.MouseMove(new Point(x, y));
        Window.MouseDown(new Point(x, y), MouseButton.Left);
        Window.MouseUp(new Point(x, y), MouseButton.Left);
        Settle();
    }

    /// <summary>A real click at the middle of a control.</summary>
    public void Click(Control on)
    {
        var at = on.TranslatePoint(new Point(on.Bounds.Width / 2, on.Bounds.Height / 2), Window)!.Value;
        Click(at.X, at.Y);
    }

    public void Close() => _window.Close();
}
