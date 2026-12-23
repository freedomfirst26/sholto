using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.Controls.MemoryMarks;
using Sholto.Interface.MainUI.ViewModels.CuePane;
using Sholto.Interface.MainUI.ViewModels.Memory;

namespace Sholto.Interface.MainUI.Views;

/// <summary>A deck's slide-out: a card listing the hot cues or, on its other side, the memory cues and saved loops. It is
/// parked at the deck's right edge so that its first few pixels (and the nub with the hot-cue count) are the closed tab.
/// Hovering the tab slides it out far enough to read the numbered flags, a click slides out the whole card, and the nub,
/// Esc or a click away puts it back. One popover edits the name and colour of any row.</summary>
public partial class CuePane : UserControl
{
    // How much of the card shows at the deck's edge: its border and the flag slivers, or the border and the full flags.
    private const double ClosedPeek = 10, HoverPeek = 33, NubWidth = 18;

    /// <summary>How far right of its open place the card sits, in pixels (0 = open). Animated by its transition.</summary>
    public static readonly StyledProperty<double> SlideOffsetProperty =
        AvaloniaProperty.Register<CuePane, double>(nameof(SlideOffset));

    /// <summary>The flags' size, from the closed tab's slivers (0) to the list's (1). Animated by its transition.</summary>
    public static readonly StyledProperty<double> FlagGrowthProperty =
        AvaloniaProperty.Register<CuePane, double>(nameof(FlagGrowth));

    private readonly TranslateTransform _slide = new();
    private readonly List<CueFlag> _flags = new(MemoryMarkMetrics.HotCuePadCount);
    private CuePaneViewModel? _vm;
    private Pose? _pose;
    private readonly Flyout _editor;
    private CueEditViewModel? _editing;
    private MemoryRowViewModel? _editWhenOpen;   // a row to edit once the card has arrived

    public CuePane()
    {
        InitializeComponent();
        Slider.RenderTransform = _slide;
        _editor = (Flyout)Resources["Editor"]!;
        _editor.Closed += (_, _) => _editing?.Close();
        DataContextChanged += (_, _) =>
        {
            if (_vm is not null)
            {
                _vm.PropertyChanged -= OnVmChanged;
                _vm.MemoryEditRequested -= OnMemoryEditRequested;
            }
            _vm = DataContext as CuePaneViewModel;
            if (_vm is null) return;
            _vm.PropertyChanged += OnVmChanged;
            _vm.MemoryEditRequested += OnMemoryEditRequested;
            _pose = null;
            Place();
        };
        // The tab's :pointerover and :focus-visible.
        Tab.Classes.CollectionChanged += (_, _) => Place();
    }

    private enum Pose { Closed, Hover, Open }

    public double SlideOffset { get => GetValue(SlideOffsetProperty); set => SetValue(SlideOffsetProperty, value); }

    public double FlagGrowth { get => GetValue(FlagGrowthProperty); set => SetValue(FlagGrowthProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SlideOffsetProperty) OnSlid();
        else if (change.Property == FlagGrowthProperty)
            for (var i = 0; i < _flags.Count; i++) _flags[i].Growth = FlagGrowth;
    }

    private void OnVmChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CuePaneViewModel.IsOpen))
        {
            _editor.Hide();
            if (_vm is { IsOpen: false }) _editWhenOpen = null;
            Place();
        }
        else if (e.PropertyName is nameof(CuePaneViewModel.IsMemorySide)) _editor.Hide();
    }

    /// <summary>The card moved. Once no more than the closed tab or its hover shows, there is no room for the switch, and the
    /// card is back on its hot cues with the memory list at its top; once it is fully out, a row waiting to be edited is.</summary>
    private void OnSlid()
    {
        _slide.X = SlideOffset;
        var tucked = SlideOffset >= Card.Width - HoverPeek;
        Switch.IsVisible = !tucked;
        if (tucked && _pose is Pose.Closed or Pose.Hover && _vm is { IsMemorySide: true })
        {
            MemoryScroll.Offset = default;
            _vm.ShowHotCues();
        }
        if (SlideOffset == 0) EditWaiting();
    }

    private void OnFlagAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is not CueFlag flag) return;
        flag.Growth = FlagGrowth;
        _flags.Add(flag);
    }

    private void OnFlagDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is CueFlag flag) _flags.Remove(flag);
    }

    /// <summary>Sends the card to where its state puts it: open, out to the flags while the tab is hovered or has the
    /// keyboard focus, or closed. Does nothing when it is already there or on its way. The layer clips it to the deck.</summary>
    private void Place()
    {
        if (_vm is null) return;
        var peeking = Tab.Classes.Contains(":pointerover") || Tab.Classes.Contains(":focus-visible");
        var pose = _vm.IsOpen ? Pose.Open : peeking ? Pose.Hover : Pose.Closed;
        if (pose == _pose) return;
        var from = _pose;
        _pose = pose;

        // While open only the nub is the tab, so the rows get their clicks; else it covers all of the card that shows.
        var shown = pose switch { Pose.Open => 0, Pose.Hover => HoverPeek, _ => ClosedPeek };
        Tab.Width = NubWidth + shown;
        Card.IsHitTestVisible = _vm.IsOpen;

        // Dropping a running transition would leave its end value, so the present place is kept by hand first.
        var (offset, growth) = (SlideOffset, FlagGrowth);
        Transitions = null;
        (SlideOffset, FlagGrowth) = (offset, growth);
        if (from is { } start && !_vm.ReducedMotion) Transitions = SlideBetween(start, pose, _vm);
        SlideOffset = pose == Pose.Open ? 0 : Card.Width - shown;
        FlagGrowth = pose == Pose.Closed ? 0 : 1;
    }

    /// <summary>The slide from one pose to another. The flags grow with a hover, or over the first part of a full
    /// slide out; on the way back they shrink over its last part.</summary>
    private Transitions SlideBetween(Pose from, Pose to, CuePaneViewModel vm)
    {
        var closing = from == Pose.Open;
        var hovering = !closing && to != Pose.Open;
        var slide = TimeSpan.FromMilliseconds(hovering ? vm.HoverMs : closing ? vm.CloseMs : vm.SlideMs);
        var grow = hovering ? slide : slide * vm.FlagGrowShare;
        Easing easing = closing ? new CubicEaseIn() : new CubicEaseOut();
        return
        [
            new DoubleTransition { Property = SlideOffsetProperty, Duration = slide, Easing = easing },
            new DoubleTransition { Property = FlagGrowthProperty, Duration = grow, Delay = closing ? slide - grow : TimeSpan.Zero, Easing = easing },
        ];
    }

    private void OnTabClick(object? sender, RoutedEventArgs e) => _vm?.Toggle();

    private void OnBackdropPressed(object? sender, PointerPressedEventArgs e) => _vm?.Close();

    private void OnHotSideClick(object? sender, RoutedEventArgs e) => _vm?.ShowHotCues();

    private void OnMemorySideClick(object? sender, RoutedEventArgs e) => _vm?.ShowMemory();

    // ---- The edit popover, shared by both sides ------------------------------------------------
    /// <summary>Shows the popover at a row whose editing has begun, with the name ready to type over.</summary>
    private void Edit(Control at, CueEditViewModel row)
    {
        _editing = row;
        row.EditingChanged += OnEditing;
        _editor.ShowAt(at);
        Dispatcher.UIThread.Post(() => (_editor.Content as Visual)
            ?.GetVisualDescendants().OfType<TextBox>().FirstOrDefault()?.Focus());
    }

    private void OnEditing(bool open)
    {
        if (open || _editing is not { } row) return;
        row.EditingChanged -= OnEditing;
        _editing = null;
        _editor.Hide();
    }

    private CueEditViewModel? EditOf(object? sender) => (sender as Control)?.DataContext as CueEditViewModel;

    private void OnNameKeyDown(object? sender, KeyEventArgs e)
    {
        if (EditOf(sender) is not { } row) return;
        if (e.Key == Key.Enter) { row.Save(); e.Handled = true; }
        else if (e.Key == Key.Escape) { row.Close(); e.Handled = true; }
    }

    private void OnSwatchClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string tag } c && Enum.TryParse<CueColour>(tag, out var colour)) EditOf(c)?.PickColour(colour);
    }

    private void OnClearNameClick(object? sender, RoutedEventArgs e) => EditOf(sender)?.ClearName();

    // A row is a button with buttons in it, and a click bubbles: the inner ones mark theirs handled, or the row would
    // take it too and open its popover.

    // ---- Hot-cue rows --------------------------------------------------------------------------
    private CuePadViewModel? PadOf(object? sender) => (sender as Control)?.DataContext as CuePadViewModel;

    private void OnPadClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || PadOf(sender) is not { } pad) return;
        _editor.Hide();
        pad.Click();
        if (pad.IsEditing) Edit(button, pad);
    }

    private void OnPadGoToClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        PadOf(sender)?.Jump();
    }

    private void OnPadModeClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        PadOf(sender)?.ToggleMode();
    }

    private void OnPadDeleteClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        PadOf(sender)?.Delete();
    }

    // ---- Memory rows ---------------------------------------------------------------------------
    private MemoryRowViewModel? MemoryOf(object? sender) => (sender as Control)?.DataContext as MemoryRowViewModel;

    private void OnMemoryRowClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || MemoryOf(sender) is not { } row) return;
        _editor.Hide();
        row.BeginEdit();
        Edit(button, row);
    }

    private void OnMemoryGoToClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        MemoryOf(sender)?.Call();
    }

    private void OnMemoryStarClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        MemoryOf(sender)?.ToggleActive();
    }

    private void OnMemoryDeleteClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        MemoryOf(sender)?.Delete();
    }

    /// <summary>Rename on the waveform: edit the row at once, or as soon as the card has slid out.</summary>
    private void OnMemoryEditRequested(MemoryRowViewModel row)
    {
        _editWhenOpen = row;
        if (SlideOffset == 0) EditWaiting();
    }

    private void EditWaiting()
    {
        if (_editWhenOpen is null) return;
        // After the rows are laid out: the memory side may have only just been shown.
        Dispatcher.UIThread.Post(() =>
        {
            var row = _editWhenOpen;
            _editWhenOpen = null;
            if (row is null || _vm is not { IsOpen: true, IsMemorySide: true }) return;
            UpdateLayout();
            if (MemoryList.ContainerFromItem(row) is not { } container) return;
            container.BringIntoView();
            UpdateLayout();   // so that the scroll is over before the popover opens, as scrolling closes it
            if (container.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Classes.Contains("row")) is not { } button) return;
            row.BeginEdit();
            Edit(button, row);
        }, DispatcherPriority.Background);
    }

    /// <summary>The list scrolled or changed length: the thumb follows, and a scroll closes the popover (its row moved).</summary>
    private void OnMemoryScrolled(object? sender, ScrollChangedEventArgs e)
    {
        var (view, extent) = (MemoryScroll.Viewport.Height, MemoryScroll.Extent.Height);
        ScrollThumb.IsVisible = extent > view && view > 0;
        if (ScrollThumb.IsVisible)
        {
            ScrollThumb.Height = view * view / extent;
            ScrollThumb.Margin = new Thickness(0, view * MemoryScroll.Offset.Y / extent, ScrollThumb.Margin.Right, 0);
        }
        if (e.OffsetDelta.Y != 0) _editor.Hide();
    }
}
