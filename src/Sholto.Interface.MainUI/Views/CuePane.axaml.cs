using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Transformation;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels.CuePane;

namespace Sholto.Interface.MainUI.Views;

/// <summary>A deck's hot-cue pane: the cue chip beside the memory chip, and the card of eight pads that slides in
/// over the waveform from the deck's right edge. The chip toggles it, a click away closes it, and the pad popover
/// edits a filled pad.</summary>
public partial class CuePane : UserControl
{
    /// <summary>Extra distance past the card's own width, so its shadow is out of sight when closed.</summary>
    private const double HiddenMargin = 40;

    private CuePaneViewModel? _vm;
    private bool _placed;

    public CuePane()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (_vm is not null) _vm.PropertyChanged -= OnVmChanged;
            _vm = DataContext as CuePaneViewModel;
            if (_vm is null) return;
            _vm.PropertyChanged += OnVmChanged;
            Place(animate: false);
        };
        Card.PropertyChanged += (_, e) =>
        {
            if (e.Property == BoundsProperty) Place(animate: false);
        };
    }

    private void OnVmChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CuePaneViewModel.IsOpen)) Place(animate: true);
    }

    /// <summary>Slides the card in (to the deck's right edge) or out (past it); the layer clips it to the deck.</summary>
    private void Place(bool animate)
    {
        if (_vm is null) return;
        if (!_placed || !animate) Card.Transitions = null;
        else
        {
            Card.Transitions = [new TransformOperationsTransition
            {
                Property = RenderTransformProperty,
                Duration = TimeSpan.FromMilliseconds(_vm.IsOpen ? _vm.SlideMs : _vm.CloseMs),
                Easing = _vm.IsOpen ? new CubicEaseOut() : new CubicEaseIn(),
            }];
        }
        var x = _vm.IsOpen ? 0 : Card.Bounds.Width + HiddenMargin;
        Card.RenderTransform = TransformOperations.Parse($"translateX({x.ToString(System.Globalization.CultureInfo.InvariantCulture)}px)");
        Card.IsHitTestVisible = _vm.IsOpen;
        _placed = true;
    }

    private void OnChipClick(object? sender, RoutedEventArgs e) => _vm?.Toggle();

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
