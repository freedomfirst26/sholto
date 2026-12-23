using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sholto.Data.Library;
using Sholto.Interface.MainUI.Controls;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The rating stars in the Track List, clicked through a real window: one click rates an unrated song; a
/// rated song only previews the change until a second click on the same star, and Esc, a click elsewhere or the
/// window running out shows the saved rating again.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class TrackListRatingClickXamlTests
{
    private const int Cell = 17;

    private static StarRatingControl StarsOf(ListBox list, int index) =>
        ((Control)list.ContainerFromIndex(index)!).GetVisualDescendants().OfType<StarRatingControl>().Single();

    private static void ClickStar(Window window, StarRatingControl stars, int star)
    {
        var at = stars.TranslatePoint(new Point((star - 0.5) * Cell, stars.Bounds.Height / 2), window)!.Value;
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static int[] RatingsSent(TrackListDragRig rig) =>
        rig.Sender.Sent.OfType<SetTrackRating>().Select(r => r.Rating).ToArray();

    private static async Task<(TrackListDragRig Rig, ListBox List, TrackRow Row)> Open(int rating)
    {
        var rig = await TrackListDragRig.CreateAsync();
        rig.Window.Show();
        Dispatcher.UIThread.RunJobs();
        var list = rig.Window.FindControl<ListBox>("TrackList")!;
        var row = rig.Vm.Tracks[0];
        row.Rating = rating;
        Dispatcher.UIThread.RunJobs();
        return (rig, list, row);
    }

    [Fact]
    public async Task A_single_click_on_an_unrated_song_sets_the_rating()
    {
        var (rig, list, _) = await Open(0);
        try
        {
            ClickStar(rig.Window, StarsOf(list, 0), 3);

            Assert.Equal([3], RatingsSent(rig));
            Assert.Equal(-1, StarsOf(list, 0).PendingRating);
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task A_single_click_on_a_rated_song_does_not_change_the_stored_rating_and_shows_the_preview()
    {
        var (rig, list, row) = await Open(2);
        try
        {
            ClickStar(rig.Window, StarsOf(list, 0), 4);

            Assert.Empty(RatingsSent(rig));
            Assert.Equal(2, row.Rating);
            Assert.Equal(2, StarsOf(list, 0).Rating);
            Assert.Equal(4, StarsOf(list, 0).PendingRating);
            Assert.Equal("Click again to change rating to 4★", ToolTip.GetTip(StarsOf(list, 0)));
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task A_second_click_on_the_same_star_within_the_window_commits_the_change()
    {
        var (rig, list, _) = await Open(2);
        try
        {
            ClickStar(rig.Window, StarsOf(list, 0), 4);
            rig.Clock.Advance(2);
            rig.Ratings.OnFrame(rig.Clock.Now);
            ClickStar(rig.Window, StarsOf(list, 0), 4);

            Assert.Equal([4], RatingsSent(rig));
            Assert.Equal(-1, StarsOf(list, 0).PendingRating);
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task The_window_running_out_reverts_to_the_saved_rating()
    {
        var (rig, list, _) = await Open(2);
        try
        {
            ClickStar(rig.Window, StarsOf(list, 0), 4);
            rig.Clock.Advance(3.2);
            rig.Ratings.OnFrame(rig.Clock.Now);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(-1, StarsOf(list, 0).PendingRating);
            ClickStar(rig.Window, StarsOf(list, 0), 4);
            Assert.Empty(RatingsSent(rig));
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task A_click_on_another_star_re_arms_at_that_star()
    {
        var (rig, list, _) = await Open(2);
        try
        {
            ClickStar(rig.Window, StarsOf(list, 0), 4);
            ClickStar(rig.Window, StarsOf(list, 0), 5);

            Assert.Empty(RatingsSent(rig));
            Assert.Equal(5, StarsOf(list, 0).PendingRating);

            ClickStar(rig.Window, StarsOf(list, 0), 5);
            Assert.Equal([5], RatingsSent(rig));
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task Esc_cancels_the_armed_change()
    {
        var (rig, list, _) = await Open(2);
        try
        {
            ClickStar(rig.Window, StarsOf(list, 0), 4);
            rig.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, null);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(-1, StarsOf(list, 0).PendingRating);
            ClickStar(rig.Window, StarsOf(list, 0), 4);
            Assert.Empty(RatingsSent(rig));
        }
        finally { rig.Window.Close(); }
    }

    [Fact]
    public async Task A_click_elsewhere_cancels_the_armed_change()
    {
        var (rig, list, _) = await Open(2);
        try
        {
            ClickStar(rig.Window, StarsOf(list, 0), 4);
            var other = (Control)list.ContainerFromIndex(1)!;
            var at = other.TranslatePoint(new Point(200, other.Bounds.Height / 2), rig.Window)!.Value;
            rig.Window.MouseDown(at, MouseButton.Left);
            rig.Window.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(-1, StarsOf(list, 0).PendingRating);
            Assert.Empty(RatingsSent(rig));
        }
        finally { rig.Window.Close(); }
    }
}
