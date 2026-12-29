using Avalonia.Controls;
using Avalonia.Interactivity;
using Sholto.Interface.MainUI.ViewModels.ProblemReports;

namespace Sholto.Interface.MainUI.Views;

/// <summary>The problem report modal's body: what the zip holds, then its path and the link to GitHub.
/// <see cref="Controls.Modal.ModalShell"/> supplies the scrim, panel, title and buttons.</summary>
public partial class ProblemReportOverlay : UserControl
{
    public ProblemReportOverlay() => InitializeComponent();

    /// <summary>Opens the issues page in the browser. Only the bare address: nothing about the DJ or the report. When no
    /// browser opens, the address is there to copy.</summary>
    private async void OnIssuesClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not ProblemReportViewModel vm || TopLevel.GetTopLevel(this) is not { } top) return;
        await top.Launcher.LaunchUriAsync(new Uri(vm.IssuesUrl));
    }
}
