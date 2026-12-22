using System;
using System.Collections.Generic;
using Avalonia.Controls.Primitives;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media.Transformation;
using Avalonia.Threading;
using Sholto.Data.Decks;
using Sholto.Data.Mixer;
using Sholto.Data.VocalClash;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Views;

public partial class DeckView : UserControl
{
    /// <summary>This deck's hot-cue pane (set by the window; null when it has none).</summary>
    public static readonly Avalonia.StyledProperty<ViewModels.CuePane.CuePaneViewModel?> CuePaneProperty =
        Avalonia.AvaloniaProperty.Register<DeckView, ViewModels.CuePane.CuePaneViewModel?>(nameof(CuePane));

    public ViewModels.CuePane.CuePaneViewModel? CuePane { get => GetValue(CuePaneProperty); set => SetValue(CuePaneProperty, value); }

    public DeckView()
    {
        InitializeComponent();

        // Forward grid-edit waveform clicks to the deck VM (two-point grid).
        var wave = this.FindControl<Controls.WaveformControl>("Waveform");
        if (wave is not null)
        {
            wave.GridAnchorClicked += secs =>
            {
                if (DataContext is DeckViewModel vm) vm.ClickGrid(secs);
            };

            // Memory editing on the waveform: click calls, drag moves, a running-loop handle resizes, right-click opens the menu.
            wave.MemoryPointClicked += id => (DataContext as DeckViewModel)?.ClickMemoryPoint(id);
            wave.MemoryPointDragged += (id, start, end, snap) => (DataContext as DeckViewModel)?.DragMemoryPoint(id, start, end, snap);
            wave.LoopEdgeDragged += (edge, sec) => (DataContext as DeckViewModel)?.DragLoopEdge(edge, sec);
            wave.MemoryPointContextRequested += id => OpenMemoryMenu(wave, id);
            wave.VocalMenuRequested += bar => OpenVocalMenu(wave, bar);
        }

        // The same on the minimap's memory glyphs (no running-loop handles there).
        var minimap = this.FindControl<Controls.MinimapControl>("Minimap");
        if (minimap is not null)
        {
            minimap.MemoryPointClicked += id => (DataContext as DeckViewModel)?.ClickMemoryPoint(id);
            minimap.MemoryPointDragged += (id, start, end, snap) => (DataContext as DeckViewModel)?.DragMemoryPoint(id, start, end, snap);
            minimap.MemoryPointContextRequested += id => OpenMemoryMenu(minimap, id);
        }
    }

    /// <summary>The lock beside the key chip: flip the deck's Key lock.</summary>
    private void OnKeyLockClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is DeckViewModel vm) vm.ToggleKeyLock();
    }

    /// <summary>The memory chip: open or close the memory panel.</summary>
    private void OnMemoryChipClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is DeckViewModel vm) vm.ToggleMemoryPanel();
    }

    /// <summary>Click anywhere outside the memory panel (the transparent backdrop) closes it.</summary>
    private void OnMemoryBackdropPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        if (DataContext is DeckViewModel vm) vm.CloseMemoryPanel();
    }

    /// <summary>Right-click on the waveform away from any memory point, with vocal bars showing: "Not vocals" when the click
    /// is on a green bar, and "Restore detected vocals" to bring back every bar the DJ has erased.</summary>
    private void OpenVocalMenu(Control target, VocalRegion? bar)
    {
        if (DataContext is not DeckViewModel vm) return;
        var items = new List<MenuItem>();
        if (bar is { } region)
        {
            var erase = new MenuItem { Header = "Not vocals" };
            erase.Click += (_, _) => vm.EraseVocalRegion(region);
            items.Add(erase);
        }
        var restore = new MenuItem { Header = "Restore detected vocals" };
        restore.Click += (_, _) => vm.RestoreVocalRegions();
        items.Add(restore);
        new ContextMenu { ItemsSource = items }.Open(target);
    }

    /// <summary>Right-click on a flag, bracket, triangle or bar: Rename, Colour (the eight swatches), Active (saved
    /// loops) and Delete, each acting on that point's row.</summary>
    private void OpenMemoryMenu(Control target, int id)
    {
        if (DataContext is not DeckViewModel vm || vm.MemoryPanel.RowFor(id) is not { } row) return;
        var palette = this.FindResource("SholtoWaveformPalette") as Theming.WaveformPalette;

        var rename = new MenuItem { Header = "Rename" };
        rename.Click += (_, _) => vm.MemoryPanel.BeginRename(id);

        var colour = new MenuItem { Header = "Colour" };
        var swatches = new List<MenuItem>();
        foreach (var c in Enum.GetValues<CueColour>())
        {
            var swatch = new MenuItem
            {
                Header = c.ToString(),
                Icon = new Controls.CueColourDot { Width = 14, Height = 14, Colour = c, Palette = palette },
            };
            swatch.Click += (_, _) => row.SetColour(c);
            swatches.Add(swatch);
        }
        colour.ItemsSource = swatches;

        var items = new List<MenuItem> { rename, colour };
        if (row.IsLoop)
        {
            var active = new MenuItem { Header = "Active loop", ToggleType = MenuItemToggleType.CheckBox, IsChecked = row.IsActive };
            active.Click += (_, _) => row.ToggleActive();
            items.Add(active);
        }
        var delete = new MenuItem { Header = "Delete" };
        delete.Click += (_, _) => row.Delete();
        items.Add(delete);

        new ContextMenu { ItemsSource = items }.Open(target);
    }

    /// <summary>Click the BPM to open the combined tune editor that slides out over
    /// the disc (↑↓ BPM, ←→ grid; ½ and reset inline).</summary>
    private void OnBpmPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        e.Handled = true;
        if (DataContext is DeckViewModel vm) vm.ToggleEditor();
    }

    /// <summary>All tune-editor buttons route here; the button's Tag names the action.
    /// One handler keeps the XAML declarative and the wiring in one place.</summary>
    private void OnTuneAction(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not DeckViewModel vm) return;
        if (sender is not Control c || c.Tag is not string action) return;
        switch (action)
        {
            case "half":   vm.ChangeBpm(BpmMultiplierOp.Toggle); break;
            case "bpm+":   vm.AdjustBpm(+0.1);                   break;
            case "bpm-":   vm.AdjustBpm(-0.1);                   break;
            case "phase-": vm.NudgeGridFine(-0.010);             break;
            case "phase+": vm.NudgeGridFine(+0.010);             break;
            case "reset":  vm.ResetToAnalysis();                 break;
            case "close":  vm.CloseEditor();                     break;
        }
    }

    /// <summary>Click anywhere outside the editor (the transparent backdrop) closes it.</summary>
    private void OnEditBackdropPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        if (DataContext is DeckViewModel vm) vm.CloseEditor();
    }
}
