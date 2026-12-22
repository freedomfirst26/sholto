using Avalonia.Controls;
using Avalonia.LogicalTree;
using Sholto.Data.Analysis;
using Sholto.Data.Messaging;
using Sholto.Data.Tracklist;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.Chips;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Glance;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.Views;

/// <summary>The Track List strip as a control: it builds from its own XAML and follows its view model's empty state.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TrackListHeaderXamlTests
{
    public TrackListHeaderXamlTests() => AvaloniaTestApp.EnsureStarted();

    [Fact]
    public void The_header_builds_with_its_chips_and_count()
    {
        var header = new TrackListHeader();

        Assert.NotNull(header.FindControl<ItemsControl>("SourceChips"));
        Assert.NotNull(header.FindControl<TextBlock>("CountText"));
    }

    [Fact]
    public void The_analyse_button_sits_right_of_Save_as_crate_with_its_guide_id()
    {
        var header = new TrackListHeader();
        var save = header.FindControl<Button>("SaveAsCrateButton")!;
        var panel = header.FindControl<StackPanel>("SaveAsCratePanel")!;
        var analyse = header.FindControl<Button>("AnalyseTrackListButton")!;

        var strip = (StackPanel)save.Parent!;
        Assert.Same(strip, analyse.Parent!.Parent);
        Assert.True(strip.Children.IndexOf((Control)analyse.Parent!) > strip.Children.IndexOf(panel));
        Assert.True(strip.Children.IndexOf(panel) > strip.Children.IndexOf(save));
        Assert.Equal("library.analyseTrackList", Sholto.Interface.MainUI.Controls.Guide.GuideTarget.GetId(analyse));
    }

    [Fact]
    public void The_stop_glyph_and_count_show_only_while_analysing()
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var vm = new TrackListViewModel(bus, bus, new RatingClickConfirm(bus, new FakeFrameClock(), Microsoft.Extensions.Options.Options.Create(new RatingClickOptions())));
        var header = new TrackListHeader { DataContext = vm };
        var idle = header.FindControl<Control>("AnalyseIdleGlyph")!;
        var running = header.FindControl<Control>("AnalyseRunningGlyph")!;
        var count = header.FindControl<TextBlock>("AnalyseCountText")!;
        Assert.True(idle.IsVisible);
        Assert.False(running.IsVisible);
        Assert.False(count.IsVisible);

        bus.Publish(new TrackListAnalysisProgressChanged(3, 10, 0, true));

        Assert.False(idle.IsVisible);
        Assert.True(running.IsVisible);
        Assert.True(count.IsVisible);
        Assert.Equal("3/10", count.Text);
    }

    [Fact]
    public void The_header_has_no_TRACK_LIST_label()
    {
        var header = new TrackListHeader();

        var texts = header.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text);
        Assert.DoesNotContain("TRACK LIST", texts);
    }

    [Fact]
    public void The_strip_and_search_build_their_chips_from_the_same_SourceChip_control()
    {
        var header = new TrackListHeader();
        var overlay = new SearchOverlay();

        var stripChip = Build(header.FindControl<ItemsControl>("SourceChips")!,
            new TrackListSourceChip(new TrackListSource("tag:dnb", TrackListSourceKind.Tag, "Drum And Bass", 16)));
        var searchChip = Build(overlay.FindControl<ItemsControl>("ChipList")!,
            new GlanceChip(GlanceChipKind.Tag, 0, "Drum And Bass"));

        Assert.Single(stripChip);
        Assert.Single(searchChip);
    }

    private List<SourceChip> Build(ItemsControl list, object item)
    {
        var built = list.ItemTemplate!.Build(item)!;
        return [.. new[] { built }.Concat(built.GetLogicalDescendants().OfType<Control>()).OfType<SourceChip>()];
    }
}
