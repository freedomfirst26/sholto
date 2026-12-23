using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.SetLists;
using Sholto.Interface.MainUI.Tests.HeadlessWindows;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>The set view in the real main window, over a Track List of three songs, driven by real clicks and keys.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class SetListWindowTests
{
    private readonly DemoSet _demo = new();

    [Fact]
    public async Task With_the_flag_off_nothing_of_set_lists_is_there()
    {
        var rig = await TrackListDragRig.CreateAsync();
        Assert.Null(rig.Vm.SetLists);
        rig.Window.Show();
        try
        {
            rig.Window.Settle();

            Assert.All(new[] { "SetListBar", "SetListSwitch", "SetListStrip", "SetListArea" },
                name => Assert.False(rig.Window.FindControl<Control>(name)!.IsVisible, name));
            var strip = rig.Window.FindControl<Control>("TrackListStrip")!;
            Assert.True(strip.IsVisible);
            // The strip still starts at the window's left edge and spans it.
            Assert.Equal(0, strip.TranslatePoint(default, rig.Window)!.Value.X);
            Assert.Equal(rig.Window.Bounds.Width, strip.Bounds.Width);
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task The_switch_swaps_the_two_lists_and_the_decks_stay_put()
    {
        var (rig, _) = await OpenAsync(JoinState.Ready, JoinState.TempoTooFar);
        try
        {
            var list = rig.Window.FindControl<Control>("TrackList")!;
            var area = rig.Window.FindControl<Control>("SetListArea")!;
            var deck = rig.Window.GetVisualDescendants().OfType<Sholto.Interface.MainUI.Views.DeckView>().First();
            var deckAt = deck.TranslatePoint(default, rig.Window);
            Assert.True(area.IsVisible);
            Assert.False(list.IsVisible);
            Assert.Equal(["Blend", "Tempo"], Nodes(rig.Window).Select(node => node.Icon.ToString()));

            Click(rig.Window, rig.Window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "ShowTrackListButton"));

            Assert.False(area.IsVisible);
            Assert.True(list.IsVisible);
            Assert.Equal(deckAt, deck.TranslatePoint(default, rig.Window));
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task Dragging_a_grip_moves_the_song()
    {
        var (rig, sets) = await OpenAsync(JoinState.Ready, JoinState.Ready);
        try
        {
            var songs = Songs(rig.Window);
            var first = songs.ContainerFromIndex(0)!;
            var last = songs.ContainerFromIndex(2)!;
            var press = first.TranslatePoint(new Point(8, 21), rig.Window)!.Value;
            var below = last.TranslatePoint(new Point(8, 38), rig.Window)!.Value;

            rig.Window.MouseMove(press);
            rig.Window.MouseDown(press, MouseButton.Left);
            rig.Window.MouseMove(below);
            rig.Window.Settle();
            Assert.True(rig.Window.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "SetDropLine").IsVisible);
            rig.Window.MouseUp(below, MouseButton.Left);
            rig.Window.Settle();

            Assert.Single(sets.Saves);
            Assert.Equal(["Song 2", "Song 3", "Song 1"], rig.Vm.SetLists!.Rows.Select(row => row.Title));
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task Delete_takes_a_song_out_of_the_set_and_not_out_of_the_hidden_track_list()
    {
        var (rig, sets) = await OpenAsync(JoinState.Ready, JoinState.Ready);
        try
        {
            var row = Songs(rig.Window).ContainerFromIndex(1)!;
            Click(rig.Window, row);
            rig.Window.MouseMove(new Point(700, 700));
            rig.Window.Settle();
            Assert.Same(rig.Window.FindResource("SholtoAccentBg"), row.GetVisualDescendants().OfType<Border>().Single(b => b.Classes.Contains("song")).Background);
            rig.Window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null);
            rig.Window.Settle();

            Assert.Single(sets.Saves);
            Assert.Equal(["Song 1", "Song 3"], rig.Vm.SetLists!.Rows.Select(row => row.Title));
            Assert.Equal(3, rig.ListPaths.Length);
            Assert.Empty(rig.Sender.Sent);
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task Clicking_a_join_opens_its_panel_under_the_row()
    {
        var (rig, _) = await OpenAsync(JoinState.Ready, JoinState.Ready);
        try
        {
            var row = Songs(rig.Window).ContainerFromIndex(0)!;
            var height = row.Bounds.Height;

            Click(rig.Window, Nodes(rig.Window)[0]);

            var panel = Assert.Single(rig.Window.GetVisualDescendants().OfType<JoinPanel>(), p => p.IsEffectivelyVisible);
            Assert.Equal(height + panel.Bounds.Height, row.Bounds.Height);
            var open = Assert.Single(Nodes(rig.Window), node => node.IsOpen);
            Assert.Equal(30, open.Bounds.Width);
            Assert.Same(rig.Vm.SetLists!.Rows[0].Join, panel.DataContext);
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task With_no_sets_only_the_large_picture_shows()
    {
        var rig = await TrackListDragRig.CreateAsync(features: new FeatureOptions { SetLists = true });
        rig.Vm.SetLists!.IsShown = true;
        rig.Window.Show();
        try
        {
            rig.Window.Settle();

            Assert.True(rig.Window.GetVisualDescendants().OfType<Viewbox>().Single(v => v.Name == "NoSets").IsEffectivelyVisible);
            Assert.False(Songs(rig.Window).IsEffectivelyVisible);
            Assert.DoesNotContain(rig.Window.GetVisualDescendants().OfType<Control>(), c => c.Name == "SetNameButton" && c.IsEffectivelyVisible);
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task Start_is_not_there_while_phrase_transitions_are_off()
    {
        var (rig, _) = await OpenAsync(JoinState.Ready);
        try
        {
            Assert.False(rig.Window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "SetPlayButton").IsEffectivelyVisible);
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task A_playing_set_lights_the_button_dims_the_played_and_counts_down()
    {
        var (rig, _) = await OpenAsync(new FeatureOptions { SetLists = true, PhraseTransitions = true }, JoinState.Ready, JoinState.Ready);
        try
        {
            var button = rig.Window.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "SetPlayButton");
            Assert.True(button.IsEffectivelyVisible);
            Assert.False(button.Classes.Contains("playing"));
            var rows = rig.Vm.SetLists!.Rows;

            var set = (await rig.Library.Bus.Ask<GetSetLists, Task<IReadOnlyList<SetListSummary>>>(new GetSetLists())).Single();
            rig.Library.Bus.Publish(new SetPlayChanged(set.Id, SetPlayStage.Armed, SetPlayReason.None, rows[1].EntryId, 0, rows[2].EntryId, 1, 6));
            rig.Window.Settle();

            Assert.True(button.Classes.Contains("playing"));
            var cells = rig.Window.GetVisualDescendants().OfType<Grid>().Where(g => g.Name == "SongCells").ToArray();
            Assert.Equal(1, cells.Count(g => g.Opacity < 1));
            var pill = Assert.Single(rig.Window.GetVisualDescendants().OfType<Button>(), b => b.Name == "JoinCountdownButton" && b.IsEffectivelyVisible);
            Assert.Contains(pill.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "6");
            Assert.Equal(["2"], rig.Window.GetVisualDescendants().OfType<Border>().Where(b => b.Name == "NextDeck" && b.IsEffectivelyVisible)
                .Select(b => ((TextBlock)b.Child!).Text));

            Click(rig.Window, pill);
            Assert.True(rows[1].Join!.IsOpen);
        }
        finally { rig.Window.Close(); }
    }

    private Task<(TrackListDragRig Rig, MemorySetLists Sets)> OpenAsync(params JoinState[] joins) =>
        OpenAsync(new FeatureOptions { SetLists = true }, joins);

    private async Task<(TrackListDragRig Rig, MemorySetLists Sets)> OpenAsync(FeatureOptions features, params JoinState[] joins)
    {
        var rig = await TrackListDragRig.CreateAsync(features: features);
        var sets = new MemorySetLists(rig.Library.Bus) { AnswersAtOnce = true };
        sets.Put(_demo.With("Harbour Friday", joins));
        rig.Vm.SetLists!.IsShown = true;
        rig.Window.Show();
        rig.Window.Settle();
        return (rig, sets);
    }

    private ListBox Songs(Window window) => window.GetVisualDescendants().OfType<ListBox>().Single(list => list.Name == "SetSongs");

    private JoinNode[] Nodes(Window window) =>
        window.GetVisualDescendants().OfType<JoinNode>().Where(node => node.IsEffectivelyVisible)
            .OrderBy(node => node.TranslatePoint(default, window)!.Value.Y).ToArray();

    private void Click(Window window, Visual target)
    {
        var at = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        window.Settle();
    }
}
