using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The Folders modal's body: the Music and Analysis rows and the recording folder card. Each Change… opens the
/// OS folder picker over the window and hands the pick to <see cref="IFoldersViewModel.Pick"/> (rows) or
/// <see cref="IRecordingFolderViewModel.Pick"/> (recording folder).
/// <see cref="Controls.Modal.ModalShell"/> supplies the scrim, panel, title and buttons.</summary>
public partial class FoldersOverlay : UserControl
{
    private const string RecordingPickerTitle = "Choose the recording folder";

    public FoldersOverlay() => InitializeComponent();

    private IRecordingFolderViewModel? RecordingFolder => (DataContext as IFoldersViewModel)?.Recording;

    private async void OnChangeRecordingFolderClick(object? sender, RoutedEventArgs e)
    {
        var vm = RecordingFolder;
        var top = TopLevel.GetTopLevel(this);
        if (vm is null || top is null) return;

        var start = vm.PathText.Length > 0 ? await top.StorageProvider.TryGetFolderFromPathAsync(vm.PathText) : null;
        var folders = await top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = RecordingPickerTitle,
            AllowMultiple = false,
            SuggestedStartLocation = start,
        });
        if (folders.Count == 0) return;
        var uri = folders[0].Path;
        vm.Pick(uri.IsFile ? uri.LocalPath : uri.ToString());
    }

    private void OnOpenRecordingFolderClick(object? sender, RoutedEventArgs e) => RecordingFolder?.Open();

    private void OnDefaultRecordingFolderClick(object? sender, RoutedEventArgs e) => RecordingFolder?.UseDefault();

    private async void OnChangeClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: FolderRowViewModel row } || DataContext is not IFoldersViewModel vm) return;
        var top = TopLevel.GetTopLevel(this);
        if (top is null) return;

        var start = row.Path is { } current ? await top.StorageProvider.TryGetFolderFromPathAsync(current) : null;
        var folders = await top.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = $"Choose the {row.Label.ToLowerInvariant()}",
            AllowMultiple = false,
            SuggestedStartLocation = start,
        });
        if (folders.Count == 0) return;
        var uri = folders[0].Path;
        vm.Pick(row, uri.IsFile ? uri.LocalPath : uri.ToString());
    }
}
