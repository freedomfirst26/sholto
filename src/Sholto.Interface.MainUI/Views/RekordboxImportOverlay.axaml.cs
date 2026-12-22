using Avalonia.Controls;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Sholto.Interface.MainUI.ViewModels.RekordboxImport;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The "Import from rekordbox" modal's body: the progress line and bar, the summary chips, the songs not
/// found with Copy list, or the error. <see cref="Controls.Modal.ModalShell"/> supplies the scrim, panel, title and
/// Close button.</summary>
public partial class RekordboxImportOverlay : UserControl
{
    public RekordboxImportOverlay() => InitializeComponent();

    /// <summary>A chip's icon, looked up by the key its stat names (this overlay's glyphs or the app's icon set).</summary>
    private void OnStatGlyphContext(object? sender, EventArgs e)
    {
        if (sender is not Path path) return;
        path.Data = path.DataContext is RekordboxImportStat stat && this.TryFindResource(stat.IconKey, out var icon)
            ? icon as Geometry
            : null;
    }

    /// <summary>Copy list: the songs not found, one path per line, onto the clipboard.</summary>
    private async void OnCopyListClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not RekordboxImportViewModel vm) return;
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null) return;
        await clipboard.SetTextAsync(vm.NotFoundText);
    }
}
