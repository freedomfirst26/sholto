using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The open set as a list, or the large dim picture when there is none. Binds to a <see cref="SetListViewModel"/>;
/// what it adds is the grip drag, which works out the gap under the pointer, and the click on a join.</summary>
public partial class SetListView : UserControl
{
    private const double DropLineInset = 6;

    public SetListView() => InitializeComponent();

    private SetListViewModel? ViewModel => DataContext as SetListViewModel;

    private void OnJoinClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control { DataContext: SetJoinViewModel join } button || ViewModel is not { } vm) return;
        vm.ToggleJoin(join);
        if (!join.IsOpen || button.FindAncestorOfType<ListBoxItem>() is not { } row) return;
        // An opened join near the bottom edge scrolls up into sight, once its panel has its height.
        SetSongs.UpdateLayout();
        row.BringIntoView();
    }

    private void OnGripPressed(object? sender, PointerPressedEventArgs e)
    {
        if (ViewModel is not { } vm || sender is not Control { DataContext: SetSongRowViewModel row } grip) return;
        if (!e.GetCurrentPoint(grip).Properties.IsLeftButtonPressed) return;
        vm.BeginDrag(row);
        e.Pointer.Capture(grip);
        e.Handled = true;
    }

    private void OnGripMoved(object? sender, PointerEventArgs e)
    {
        if (ViewModel is not { IsDragging: true } vm) return;
        var y = e.GetPosition(SetSongs).Y;
        var gap = 0;
        var lineY = 0.0;
        // The first row whose middle is below the pointer; past the last one, the end.
        foreach (var container in SetSongs.GetRealizedContainers().OrderBy(SetSongs.IndexFromContainer))
        {
            var top = container.TranslatePoint(default, SetSongs)?.Y ?? 0;
            gap = SetSongs.IndexFromContainer(container);
            lineY = top;
            if (y < top + container.Bounds.Height / 2) break;
            gap++;
            lineY = top + container.Bounds.Height;
        }
        vm.UpdateDrag(gap);
        SetDropLine.Margin = new Thickness(DropLineInset, Math.Max(0, lineY - SetDropLine.Height / 2), DropLineInset, 0);
        SetDropLine.IsVisible = true;
    }

    private void OnGripReleased(object? sender, PointerReleasedEventArgs e)
    {
        ViewModel?.CompleteDrag();
        SetDropLine.IsVisible = false;
        e.Pointer.Capture(null);
    }

    private void OnGripCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        ViewModel?.CancelDrag();
        SetDropLine.IsVisible = false;
    }
}
