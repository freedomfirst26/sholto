using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Sholto.Data.ProblemReports;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests.ProblemReports;

/// <summary>The problem report in the real window: the Settings menu opens it, it says plainly that track names are in the
/// logs, and the saved report shows its path and the public-issues warning.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class ProblemReportOverlayXamlTests
{
    [Fact]
    public async Task The_menu_opens_it_and_it_warns_before_and_after_saving()
    {
        var window = (await TrackListDragRig.CreateAsync()).Window;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            window.GetLogicalDescendants().OfType<MenuItem>().Single(m => m.Header as string == "Save a problem report…")
                .RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(Visible(window), text => text.Contains("names of tracks", StringComparison.Ordinal));
            Assert.DoesNotContain(Visible(window), text => text.Contains("Issues are public", StringComparison.Ordinal));

            var vm = Assert.IsType<MainViewModel>(window.DataContext);
            Publish(vm, new ProblemReportChanged(ProblemReportPhase.Saved, "/home/dj/Downloads/report.zip", null));
            Dispatcher.UIThread.RunJobs();

            Assert.Contains("/home/dj/Downloads/report.zip", Visible(window));
            Assert.Contains("https://github.com/freedomfirst26/sholto/issues", Visible(window));
            Assert.Contains(Visible(window), text => text.Contains("Issues are public", StringComparison.Ordinal));
            Assert.DoesNotContain(Visible(window), text => text.Contains("names of tracks", StringComparison.Ordinal));
        }
        finally { window.Close(); }
    }

    private void Publish(MainViewModel vm, ProblemReportChanged e) =>
        ((Sholto.Data.Messaging.IEventHandler<ProblemReportChanged>)vm.ProblemReport).Handle(e);

    private IReadOnlyList<string> Visible(Window window) =>
        [.. window.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text ?? "")];
}
