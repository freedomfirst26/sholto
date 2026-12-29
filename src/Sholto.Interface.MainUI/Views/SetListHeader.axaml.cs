using Avalonia.Controls;
using Avalonia.Interactivity;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The strip above a set. Binds to a <see cref="SetListViewModel"/>; what it adds is the click on a set in the
/// menu and on START, STOP or LOAD NEXT.</summary>
public partial class SetListHeader : UserControl
{
    public SetListHeader() => InitializeComponent();

    private void OnSetClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SetPickerRow set } && DataContext is SetListViewModel vm) vm.Picker.Choose(set.Id);
    }

    private void OnLoadNextClick(object? sender, RoutedEventArgs e) => (DataContext as SetListViewModel)?.LoadNext();

    private void OnPlayClick(object? sender, RoutedEventArgs e) => (DataContext as SetListViewModel)?.TogglePlay();
}
