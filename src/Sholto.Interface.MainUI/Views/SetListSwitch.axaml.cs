using Avalonia.Controls;
using Avalonia.Interactivity;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The switch at the left of the strip above the list: Track List or set list.</summary>
public partial class SetListSwitch : UserControl
{
    public SetListSwitch() => InitializeComponent();

    private void OnTrackListClick(object? sender, RoutedEventArgs e) => Show(set: false);

    private void OnSetListClick(object? sender, RoutedEventArgs e) => Show(set: true);

    private void Show(bool set)
    {
        if (DataContext is SetListViewModel vm) vm.IsShown = set;
    }
}
