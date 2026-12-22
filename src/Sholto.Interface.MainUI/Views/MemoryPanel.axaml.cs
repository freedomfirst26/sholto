using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.MemoryPanel;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The memory panel's view: routes each row's clicks to its <see cref="MemoryRowViewModel"/> and focuses
/// the name box when a rename starts.</summary>
public partial class MemoryPanel : UserControl
{
    private MemoryPanelViewModel? _watched;

    public MemoryPanel()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (_watched is not null) _watched.RenameStarted -= OnRenameStarted;
            _watched = DataContext as MemoryPanelViewModel;
            if (_watched is not null) _watched.RenameStarted += OnRenameStarted;
        };
    }

    private MemoryRowViewModel? RowOf(object? sender) => (sender as Control)?.DataContext as MemoryRowViewModel;

    /// <summary>A click on a row (outside its buttons and name): call the point.</summary>
    private void OnRowPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (RowOf(sender) is not { IsRenaming: false } row) return;
        e.Handled = true;
        row.Call();
    }

    /// <summary>A click on the name calls the point (as the row); a double-click opens the name box.</summary>
    private void OnNamePressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || RowOf(sender) is not { } row) return;
        e.Handled = true;
        if (e.ClickCount >= 2) _watched?.BeginRename(row.Id);
        else row.Call();
    }

    private void OnNameKeyDown(object? sender, KeyEventArgs e)
    {
        if (RowOf(sender) is not { } row) return;
        switch (e.Key)
        {
            case Key.Enter: row.CommitRename(); e.Handled = true; break;
            case Key.Escape: row.CancelRename(); e.Handled = true; break;
        }
    }

    private void OnNameLostFocus(object? sender, RoutedEventArgs e) => RowOf(sender)?.CommitRename();

    private void OnDotClick(object? sender, RoutedEventArgs e) => RowOf(sender)?.ToggleColourPicker();

    private void OnSwatchClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { Tag: string tag } && Enum.TryParse<CueColour>(tag, out var colour))
            RowOf(sender)?.SetColour(colour);
    }

    private void OnStarClick(object? sender, RoutedEventArgs e) => RowOf(sender)?.ToggleActive();

    private void OnDeleteClick(object? sender, RoutedEventArgs e) => RowOf(sender)?.Delete();

    private void OnCloseClick(object? sender, RoutedEventArgs e) => _watched?.Close();

    /// <summary>Focus the row's name box once it is shown, with the old name selected.</summary>
    private void OnRenameStarted(MemoryRowViewModel row) =>
        Dispatcher.UIThread.Post(() =>
        {
            var box = RowsList.GetVisualDescendants().OfType<TextBox>()
                .FirstOrDefault(t => t.Name == "NameBox" && ReferenceEquals(t.DataContext, row));
            if (box is null) return;
            box.Focus();
            box.SelectAll();
        }, DispatcherPriority.Background);
}
