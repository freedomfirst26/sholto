using Microsoft.Extensions.Options;
using Avalonia.Controls;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Library;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Controls.Knob;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Models;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Glance;
using Sholto.Interface.MainUI.Views;
using Sholto.Interface.MainUI.PhraseTransitions;
using Sholto.Interface.MainUI.Tests.ViewModels;

namespace Sholto.Interface.MainUI.Tests.Glance;

/// <summary>The Glance overlay shown in a headless window over a real <see cref="MainViewModel"/> whose Glance is the
/// <see cref="GlanceRig"/>'s, so a click on the overlay can be read off the commands the rig logs.</summary>
internal sealed class SearchOverlayRig
{
    public GlanceRig Rig { get; }
    public MainViewModel Vm { get; }
    public SearchOverlay Overlay { get; } = new();

    public SearchOverlayRig(bool keyboardShortcuts = false)
    {
        Rig = new GlanceRig(keyboardShortcuts: keyboardShortcuts);
        var bus = Rig.Bus;
        var themes = new ThemeStackFactory(new RecordingLogFactory()).Build();
        var appThread = new ImmediateAppThread();
        var deck1 = new DeckViewModelFactory(bus, bus, themes.Context, Options.Create(new FeatureOptions { ShowSectionMap = false }),
            Options.Create(new DeckViewOptions()), Options.Create(new WaveformStyleOptions()), new NoPeaksFactory(), new DiscBloomFactory(new ManualFrameClock()), new ManualFrameClock(), new TransitionWindowFactory(), new RideAlongProjector()).Create(0);
        var deck2 = new DeckViewModelFactory(bus, bus, themes.Context, Options.Create(new FeatureOptions { ShowSectionMap = false }),
            Options.Create(new DeckViewOptions()), Options.Create(new WaveformStyleOptions()), new NoPeaksFactory(), new DiscBloomFactory(new ManualFrameClock()), new ManualFrameClock(), new TransitionWindowFactory(), new RideAlongProjector()).Create(1);
        Vm = new MainViewModelBuilder(bus, appThread, themes, new TagRecency(), Rig.Library, Rig.Glance, deck1, deck2, Rig.Ratings).Build();
        // The overlay draws from the theme's brushes, which the real window publishes to its resources.
        var window = new Window { Width = 1100, Height = 760 };
        window.Resources.MergedDictionaries.Add(new ThemeBrushesFactory().Create(themes.Catalog.All[0]));
        window.Content = Overlay;
        Overlay.DataContext = Vm;
        window.Show();
    }
}
