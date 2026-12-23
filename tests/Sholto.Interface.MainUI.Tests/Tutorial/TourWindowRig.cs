using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decoding;
using Sholto.App.Lifecycle;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Data.Tutorial;
using Sholto.Interface.Faceplate;
using Sholto.Interface.Faceplate.Devices.DdjFlx4;
using Sholto.Interface.Faceplate.Model;
using Sholto.Interface.Faceplate.Views;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.Views;
using Sholto.Interface.MainUI.Tests.HeadlessWindows;

namespace Sholto.Interface.MainUI.Tests.Tutorial;

/// <summary>The real main window, shown headless, over a <see cref="TestMainViewModelFactory"/> main view model that
/// holds a real tour: the bundled script, a memory progress store, a reduced-motion preference and a hand-driven
/// clock. The tour talks to its own bus (the store is registered there before the tour reads its progress, which
/// happens while the main view model is built). Keys are pressed on the window, and the modal key router records
/// which modal each routed key went to.</summary>
internal sealed class TourWindowRig
{
    public TourWindowRig()
    {
        AvaloniaTestApp.EnsureStarted();
        var store = new MemoryTutorialProgressStore();
        TourBus.Register<SaveTutorialProgress>(store);
        TourBus.Register<GetTutorialProgress, Task<TutorialProgress>>(store);
        var tours = new TutorialViewModelFactory(new TutorialScriptLoader(new TutorialScriptFactory()), TourBus, TourBus,
            TourBus, new ImmediateAppThread(), new ManualFrameClock(), new FixedMotionPreference(true),
            Options.Create(new TutorialOptions()), Options.Create(new GuideOptions()), new TourMenuViewModelFactory());
        var app = new TestMainViewModelFactory(tours).Create(new AudioFileDecoder([]));
        Vm = app.Vm;
        Bus = app.Bus;
        var themes = new ThemeStackFactory(new RecordingLogFactory()).Build();
        var overlay = new FaceplateOverlayFactory(new FaceplateDocLoader(new FaceplateDocFactory()), app.Bus, app.Bus).Create(new DdjFlx4Faceplate());
        Window = new MainWindow(overlay, themes.Catalog, Router, new AppIconFactory(), new ThemeBrushesFactory(),
            new RecordingLogFactory(), new ModalScrimBrushFactory(Options.Create(new ModalBlurOptions())), new ModalBlurFactory(Options.Create(new ModalBlurOptions()))) { DataContext = Vm };
        Window.Show();
        Settle();
    }

    public DataBus TourBus { get; } = new(new ThrowingFailureSink());

    /// <summary>The bus the main view model is on.</summary>
    public DataBus Bus { get; }

    public RecordingModalKeyRouter Router { get; } = new();

    public MainViewModel Vm { get; }

    public ITutorialViewModel Tour => Vm.Tutorial!;

    public MainWindow Window { get; }

    public Grid RootGrid => (Grid)Window.Content!;

    public GuideLayer Layer => RootGrid.FindControl<Panel>("GuideHost")!.Children.OfType<GuideLayer>().Single();

    public GuideSpotlight Spotlight => Layer.FindControl<GuideSpotlight>("Spotlight")!;

    /// <summary>A real left click at the centre of <paramref name="control"/>.</summary>
    public void Click(Control control)
    {
        var at = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), Window)!.Value;
        Window.MouseDown(at, MouseButton.Left);
        Window.MouseUp(at, MouseButton.Left);
        Settle();
    }

    public void Press(Key key)
    {
        Window.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, null);
        Settle();
    }

    /// <summary>Runs layout and the dispatcher until the window is still.</summary>
    public void Settle() => Window.Settle();

    public void Close() => Window.Close();

    /// <summary>The real router, recording the modal each key was routed to.</summary>
    public sealed class RecordingModalKeyRouter : IModalKeyRouter
    {
        private readonly ModalKeyRouter _inner = new();

        public List<(IModal Modal, Key Key)> Routed { get; } = [];

        public bool Route(IModal modal, Key key, KeyModifiers modifiers)
        {
            Routed.Add((modal, key));
            return _inner.Route(modal, key, modifiers);
        }
    }
}
