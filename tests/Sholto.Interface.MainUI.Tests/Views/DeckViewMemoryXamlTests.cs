using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Microsoft.Extensions.Options;
using Sholto.Data.Analysis;
using Sholto.Data.Appearance;
using Sholto.Data.Cues;
using Sholto.Data.Loading;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Tests.Tutorial;
using Sholto.Interface.MainUI.Tests.ViewModels;
using Sholto.Interface.MainUI.ViewModels.CuePane;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Views;

/// <summary>Memory cues on the deck itself: they are listed only in the slide-out (no chip, no panel over the disc), and
/// Rename in a flag's right-click menu opens it.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class DeckViewMemoryXamlTests
{
    [Fact]
    public void The_deck_lists_memory_only_in_its_slide_out()
    {
        var view = new DeckView { DataContext = new DeckViewModelRig().Deck };
        Assert.Single(view.GetLogicalDescendants().OfType<CuePane>());
        Assert.DoesNotContain(view.GetLogicalDescendants().OfType<Control>(),
            c => c.Name?.Contains("Memory", StringComparison.Ordinal) == true && c.FindLogicalAncestorOfType<CuePane>() is null);
    }

    [Fact]
    public void Rename_in_a_flags_menu_opens_the_slide_out_at_that_row()
    {
        var rig = new DeckViewModelRig();
        var peaks = Enumerable.Repeat(0.5f, 2000).ToArray();
        rig.Bus.Publish(rig.Content(0, DeckLoadState.Loaded, true, rig.EmptyAnalysis() with
        {
            Peaks = new WaveformPeaks([.. peaks.Select(p => -p)], peaks, peaks, peaks, peaks, SamplesPerPeak: 1024, SampleRate: 48000), Bpm = 120,
        }, rig.SomeTrack));
        rig.Bus.Publish(new DeckMemoryChanged(0, [new MemoryPoint(5, 0, null, CueColour.Red, "In", false)]));
        var pane = new CuePaneViewModel(new CueDeckCardViewModel(0, rig.Bus, rig.Bus, new BarBeatFormatter()), rig.Deck.Memory,
            Options.Create(new CuePaneOptions()), new FixedMotionPreference(true));
        var view = new DeckView { DataContext = rig.Deck, CuePane = pane };
        var window = new TourTestWindow(1200, 300, view);
        try
        {
            window.Settle();
            var wave = view.FindControl<WaveformControl>("Waveform")!;
            ContextMenu? menu = null;
            wave.MemoryPointContextRequested += id => Assert.Equal(5, id);
            using var opened = ContextMenu.OpenedEvent.AddClassHandler<ContextMenu>((m, _) => menu = m);
            // The cue is at the playhead, the waveform's middle, with its flag near the top.
            var flag = wave.TranslatePoint(new Point(wave.Bounds.Width / 2 + 5, 20), window.Window)!.Value;
            window.Window.MouseMove(flag);
            window.Window.MouseDown(flag, MouseButton.Right);
            window.Window.MouseUp(flag, MouseButton.Right);
            window.Settle();
            Assert.NotNull(menu);
            var rename = menu.Items.OfType<MenuItem>().First(i => (string?)i.Header == "Rename");
            rename.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.True(pane.IsOpen && pane.IsMemorySide);
        }
        finally { window.Close(); }
    }
}
