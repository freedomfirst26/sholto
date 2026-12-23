using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.Tests.RekordboxImport;

/// <summary>Settings ▸ Import rekordbox library… in the real window: listed only with Features.RekordboxImport on.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class RekordboxImportMenuTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_menu_item_follows_the_feature_flag(bool on)
    {
        var rig = await TrackListDragRig.CreateAsync(features: new FeatureOptions { RekordboxImport = on });
        await AssertListedAsync(rig, on);
    }

    [Fact]
    public async Task The_menu_item_is_hidden_by_default() => await AssertListedAsync(await TrackListDragRig.CreateAsync(), false);

    private static Task AssertListedAsync(TrackListDragRig rig, bool listed)
    {
        var window = rig.Window;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            var items = window.GetLogicalDescendants().OfType<MenuItem>().ToList();
            Assert.Equal(listed, items.Single(m => m.Header as string == "Import rekordbox library…").IsVisible);
            Assert.True(items.Single(m => m.Header as string == "Folders…").IsVisible);
        }
        finally { window.Close(); }
        return Task.CompletedTask;
    }
}
