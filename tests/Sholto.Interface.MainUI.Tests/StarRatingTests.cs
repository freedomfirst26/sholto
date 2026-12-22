using Microsoft.Extensions.Options;
using Sholto.Data.Library;
using Sholto.Data.Messaging;
using Sholto.Data.Tracklist;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>Setting and clearing a star rating from the Track List: one click rates an unrated song, a rated song
/// changes only on a second click on the same star inside the confirm window.</summary>
public class StarRatingTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly FakeFrameClock _clock = new();
    private readonly RatingClickConfirm _ratings;
    private readonly TrackListViewModel _vm;
    private readonly F9RecordingCommandHandler<SetTrackRating> _sent = new();
    private readonly TrackRowFactory _rows;

    public StarRatingTests()
    {
        AvaloniaTestApp.EnsureStarted();
        _rows = new TrackRowFactory(new ThemeStackFactory(new RecordingLogFactory()).Build().Context);
        _ratings = new RatingClickConfirm(_bus, _clock, Options.Create(new RatingClickOptions()));
        _vm = new TrackListViewModel(_bus, _bus, _ratings);
        _bus.Register<SetTrackRating>(_sent);
    }

    private TrackRow Row(string path, int rating) =>
        _rows.Create(new TrackSummary(path, "Title", "Artist", TimeSpan.FromMinutes(3)) { Rating = rating });

    private int[] Sent => _sent.Received.Select(r => r.Rating).ToArray();

    private void Wait(double seconds)
    {
        _clock.Advance(seconds);
        _ratings.OnFrame(_clock.Now);
    }

    [Theory]
    [InlineData(0, 3, 3)]
    [InlineData(2, 5, 5)]
    [InlineData(4, 1, 1)]
    [InlineData(3, 3, 0)]
    [InlineData(1, 1, 0)]
    [InlineData(2, 0, 2)]
    [InlineData(2, 6, 2)]
    public void The_rating_a_star_proposes_is_that_star_or_a_clear_on_the_current_one(int current, int clicked, int expected) =>
        Assert.Equal(expected, current.AfterClick(clicked));

    [Fact]
    public void One_click_on_an_unrated_song_sets_its_rating()
    {
        var row = Row("/m/a.mp3", 0);

        _vm.ClickStar(row, 4);

        Assert.Equal([4], Sent);
        Assert.Equal("/m/a.mp3", _sent.Received.Single().FilePath);
        Assert.Null(row.PendingRating);
    }

    [Fact]
    public void One_click_on_a_rated_song_only_previews_the_change_and_sends_nothing()
    {
        var row = Row("/m/a.mp3", 2);

        _vm.ClickStar(row, 5);

        Assert.Empty(Sent);
        Assert.Equal(2, row.Rating);
        Assert.Equal(5, row.PendingRating);
        Assert.Equal(5, row.PendingStars);
        Assert.Equal("Click again to change rating to 5★", row.RatingTip);
    }

    [Fact]
    public void A_second_click_on_the_same_star_within_the_window_commits_it()
    {
        var row = Row("/m/a.mp3", 2);

        _vm.ClickStar(row, 5);
        Wait(2.9);
        _vm.ClickStar(row, 5);

        Assert.Equal([5], Sent);
        Assert.Null(row.PendingRating);
        Assert.Equal(-1, row.PendingStars);
    }

    [Fact]
    public void The_window_running_out_shows_the_old_rating_again_and_a_late_click_only_re_arms()
    {
        var row = Row("/m/a.mp3", 2);

        _vm.ClickStar(row, 5);
        Wait(3.1);

        Assert.Null(row.PendingRating);
        Assert.Equal("2 of 5 stars (click a star twice to change it)", row.RatingTip);

        _vm.ClickStar(row, 5);
        Assert.Empty(Sent);
        Assert.Equal(5, row.PendingRating);
    }

    [Fact]
    public void A_click_after_the_window_with_no_frame_between_re_arms_instead_of_committing()
    {
        var row = Row("/m/a.mp3", 2);

        _vm.ClickStar(row, 5);
        _clock.Advance(3.5);
        _vm.ClickStar(row, 5);

        Assert.Empty(Sent);
        Assert.Equal(5, row.PendingRating);
    }

    [Fact]
    public void A_click_on_another_star_re_arms_at_that_star()
    {
        var row = Row("/m/a.mp3", 2);

        _vm.ClickStar(row, 5);
        _vm.ClickStar(row, 4);
        Assert.Empty(Sent);
        Assert.Equal(4, row.PendingRating);

        Wait(2.5);
        _vm.ClickStar(row, 4);
        Assert.Equal([4], Sent);
    }

    [Fact]
    public void Arming_another_song_drops_the_first_preview()
    {
        var a = Row("/m/a.mp3", 2);
        var b = Row("/m/b.mp3", 3);

        _vm.ClickStar(a, 5);
        _vm.ClickStar(b, 1);
        _vm.ClickStar(a, 5);

        Assert.Empty(Sent);
        Assert.Null(b.PendingRating);
        Assert.Equal(5, a.PendingRating);
    }

    [Fact]
    public void Clearing_a_rating_needs_the_same_two_clicks_on_the_current_star()
    {
        var row = Row("/m/a.mp3", 3);

        _vm.ClickStar(row, 3);
        Assert.Empty(Sent);
        Assert.Equal(0, row.PendingRating);
        Assert.Equal("Click again to clear the rating", row.RatingTip);

        _vm.ClickStar(row, 3);
        Assert.Equal([0], Sent);
    }

    [Fact]
    public void Cancelling_drops_the_preview_and_reports_whether_anything_was_armed()
    {
        var row = Row("/m/a.mp3", 2);
        Assert.False(_vm.CancelPendingRating());

        _vm.ClickStar(row, 5);
        Assert.True(_vm.CancelPendingRating());

        Assert.Null(row.PendingRating);
        _vm.ClickStar(row, 5);
        Assert.Empty(Sent);
    }

    [Fact]
    public void Rating_a_song_by_key_sends_that_exact_rating_at_once_clamped_and_nothing_without_a_song()
    {
        _vm.RateSong("/m/a.mp3", 5);
        _vm.RateSong("/m/a.mp3", 0);
        _vm.RateSong("/m/a.mp3", 9);
        _vm.RateSong(null, 3);

        Assert.Equal([5, 0, 5], Sent);
    }

    [Fact]
    public void The_rating_header_shows_its_sort_arrow_once_the_App_announces_the_sort()
    {
        Assert.Equal("", _vm.RatingSortMark);

        _bus.Publish(new TrackListChanged([], 0) { SortColumn = TrackListSortColumn.Rating, SortAscending = false });

        Assert.Equal("▼", _vm.RatingSortMark);
        Assert.Equal("", _vm.ArtistSortMark);
    }

    [Fact]
    public void The_confirm_window_defaults_to_three_seconds() =>
        Assert.Equal(3000, new RatingClickOptions().ConfirmWindowMs);
}
