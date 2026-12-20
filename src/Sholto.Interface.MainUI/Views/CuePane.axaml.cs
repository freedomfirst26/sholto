using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sholto.Data;
using Sholto.Interface.MainUI.ViewModels.CuePane;

namespace Sholto.Interface.MainUI.Views;

/// <summary>A deck's slide-out cue panel: slides over the deck from the window edge, level with it. The tab toggles
/// it, the panel's free edge drags its width, and the pad popover edits a filled pad.</summary>
public partial class CuePane : UserControl
{
    private CuePaneViewModel? _vm;
    private bool _dragging;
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
        PropertyChanged += (_, e) =>
        {
            if (e.Property == BoundsProperty) Place(animate: false);
        };
    }

    private void OnVmChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(CuePaneViewModel.IsOpen)) Place(animate: true);
        else if (e.PropertyName is nameof(CuePaneViewModel.TotalWidth)) Place(animate: false);
    }

    /// <summary>Slides the control so the panel is out (tab + panel visible) or in (only the tab shows).</summary>
    private void Place(bool animate)
    {
        if (_vm is null) return;
        if (!_placed || !animate) Transitions = null;
        else
        {
            Transitions = [new TransformOperationsTransition
            {
                Property = RenderTransformProperty,
                Duration = TimeSpan.FromMilliseconds(_vm.IsOpen ? _vm.SlideMs : _vm.CloseMs),
                Easing = _vm.IsOpen ? new CubicEaseOut() : new CubicEaseIn(),
            }];
        }
        var x = _vm.IsOpen ? 0 : _vm.Width;
        RenderTransform = TransformOperations.Parse($"translateX({x.ToString(System.Globalization.CultureInfo.InvariantCulture)}px)");
        Body.IsHitTestVisible = Edge.IsHitTestVisible = _vm.IsOpen;
        _placed = true;
    }

    private void OnTabClick(object? sender, RoutedEventArgs e) => _vm?.Toggle();

    private void OnEdgePressed(object? sender, PointerPressedEventArgs e)
    {
        if (_vm is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _dragging = true;
        e.Pointer.Capture((IInputElement?)sender);
        e.Handled = true;
    }

    private void OnEdgeMoved(object? sender, PointerEventArgs e)
    {
        if (!_dragging || _vm is null || Parent is not Visual parent) return;
        var x = e.GetPosition(parent).X;
        _vm.SetWidth(parent.Bounds.Width - x - _vm.TabWidth);
    }

    private void OnEdgeReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_dragging) return;
        _dragging = false;
        e.Pointer.Capture(null);
        _vm?.Commit();
    }

    private static CuePadViewModel? PadOf(object? sender) => (sender as Control)?.DataContext as CuePadViewModel;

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

    private void OnPadSaveClick(object? sender, RoutedEventArgs e) => PadOf(sender)?.Save();

    private void OnPadDeleteClick(object? sender, RoutedEventArgs e) => PadOf(sender)?.Delete();

    private void OnAddMemoryClick(object? sender, RoutedEventArgs e) => (_vm?.Card)?.AddMemory();

    private static CueMemoryRowViewModel? RowOf(object? sender) => (sender as Control)?.DataContext as CueMemoryRowViewModel;

    private void OnRowDotClick(object? sender, RoutedEventArgs e) => RowOf(sender)?.ToggleColourPicker();

    private void OnRowSwatchClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string tag } c && Enum.TryParse<CueColour>(tag, out var colour))
            RowOf(c)?.SetColour(colour);
    }

    private void OnRowDeleteClick(object? sender, RoutedEventArgs e) => RowOf(sender)?.Delete();

    private void OnRowNameKeyDown(object? sender, KeyEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        if (e.Key == Key.Enter) { row.CommitName(); e.Handled = true; }
        else if (e.Key == Key.Escape) { row.Update(row.Point); e.Handled = true; }
    }

    private void OnRowNameLostFocus(object? sender, RoutedEventArgs e) => RowOf(sender)?.CommitName();
}
