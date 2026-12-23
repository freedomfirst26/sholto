using Avalonia.Controls;
using Avalonia.Interactivity;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.Controls.SetLists;

/// <summary>An open join: its two songs, the window between them and the few things to set. Its DataContext is the join;
/// everything in it binds to that join's <see cref="SetJoinViewModel.Panel"/>, which is there while it is open. What this
/// adds is the clicks and the drag.</summary>
public partial class JoinPanel : UserControl
{
    public JoinPanel()
    {
        InitializeComponent();
        SongPair.HandleGrabbed += handle => ViewModel?.BeginDrag(handle);
        SongPair.HandleDragged += (bar, free) => ViewModel?.DragTo(bar, free);
        SongPair.HandleReleased += () => ViewModel?.CompleteDrag();
        SongPair.HandleLost += () => ViewModel?.CancelDrag();
    }

    private JoinPanelViewModel? ViewModel => (DataContext as SetJoinViewModel)?.Panel;

    private void OnBlendClick(object? sender, RoutedEventArgs e) => ViewModel?.Choose(JoinStyle.Blend);

    private void OnCutClick(object? sender, RoutedEventArgs e) => ViewModel?.Choose(JoinStyle.Cut);

    private void OnShorterClick(object? sender, RoutedEventArgs e) => ViewModel?.Shorten();

    private void OnLongerClick(object? sender, RoutedEventArgs e) => ViewModel?.Lengthen();
}
