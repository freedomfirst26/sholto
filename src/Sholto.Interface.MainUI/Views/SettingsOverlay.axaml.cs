using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The Settings modal's body (Settings ▸ Settings…): two cards, the backspin time and distance knobs, and the
/// recording folder card, whose Change… opens the OS folder picker over the window and hands the pick to
/// <see cref="IRecordingFolderViewModel.Pick"/>. <see cref="Controls.Modal.ModalShell"/> supplies the scrim, panel,
/// title, Close button and keys.</summary>
public partial class SettingsOverlay : UserControl
{
    private const string PickerTitle = "Choose the recording folder";

    public SettingsOverlay()
    {
        InitializeComponent();
    }

    private IRecordingFolderViewModel? RecordingFolder => (DataContext as ISettingsViewModel)?.RecordingFolder;

    private async void OnChangeRecordingFolderClick(object? sender, RoutedEventArgs e)
    {
        var vm = RecordingFolder;
        var top = TopLevel.GetTopLevel(this);
        if (vm is null || top is null) return;

        var start = vm.PathText.Length > 0 ? await top.StorageProvider.TryGetFolderFromPathAsync(vm.PathText) : null;
        var folders = await top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = PickerTitle,
            AllowMultiple = false,
            SuggestedStartLocation = start,
        });
        if (folders.Count == 0) return;
        var uri = folders[0].Path;
        vm.Pick(uri.IsFile ? uri.LocalPath : uri.ToString());
    }

    private void OnOpenRecordingFolderClick(object? sender, RoutedEventArgs e) => RecordingFolder?.Open();

    private void OnDefaultRecordingFolderClick(object? sender, RoutedEventArgs e) => RecordingFolder?.UseDefault();
}
