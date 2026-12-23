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

namespace Sholto.Interface.MainUI.Views;

/// <summary>A deck's hot-cue pane: the card of eight rows, parked at the deck's right edge so that its first few pixels
/// (and the nub with the count) are the closed tab. Hovering the tab slides it out far enough to read the numbered
/// flags, a click slides out the whole card, and the nub, Esc or a click away puts it back. The pad popover edits a
/// filled pad.</summary>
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

    public CuePane()
    {
        InitializeComponent();
        Slider.RenderTransform = _slide;
        DataContextChanged += (_, _) =>
        {
            if (_vm is not null) _vm.PropertyChanged -= OnVmChanged;
            _vm = DataContext as CuePaneViewModel;
            if (_vm is null) return;
            _vm.PropertyChanged += OnVmChanged;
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
        if (change.Property == SlideOffsetProperty) _slide.X = SlideOffset;
        else if (change.Property == FlagGrowthProperty)
            for (var i = 0; i < _flags.Count; i++) _flags[i].Growth = FlagGrowth;
    }

    private void OnVmChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CuePaneViewModel.IsOpen)) Place();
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

    private CuePadViewModel? PadOf(object? sender) => (sender as Control)?.DataContext as CuePadViewModel;

    private void OnPadClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || PadOf(sender) is not { } pad) return;
        pad.EditingChanged -= OnEditing;
        pad.Click();
        if (!pad.IsEditing) return;
        void OnEditing(bool open)
        {
            if (open) return;
            pad.EditingChanged -= OnEditing;
            FlyoutBase.GetAttachedFlyout(button)?.Hide();
        }
        pad.EditingChanged += OnEditing;
        FlyoutBase.ShowAttachedFlyout(button);
        Dispatcher.UIThread.Post(() => ((FlyoutBase.GetAttachedFlyout(button) as Flyout)?.Content as Visual)
            ?.GetVisualDescendants().OfType<TextBox>().FirstOrDefault()?.Focus());
    }

    private void OnPadNameKeyDown(object? sender, KeyEventArgs e)
    {
        if (PadOf(sender) is not { } pad) return;
        if (e.Key == Key.Enter) { pad.Save(); e.Handled = true; }
        else if (e.Key == Key.Escape) { pad.Close(); e.Handled = true; }
    }

    private void OnPadSwatchClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string tag } c && Enum.TryParse<CueColour>(tag, out var colour) && PadOf(c) is { } pad)
            pad.PickColour(colour);
    }

    private void OnPadClearNameClick(object? sender, RoutedEventArgs e) => PadOf(sender)?.ClearName();

    private void OnPadModeClick(object? sender, RoutedEventArgs e) => PadOf(sender)?.ToggleMode();

    private void OnPadDeleteClick(object? sender, RoutedEventArgs e) => PadOf(sender)?.Delete();
}
