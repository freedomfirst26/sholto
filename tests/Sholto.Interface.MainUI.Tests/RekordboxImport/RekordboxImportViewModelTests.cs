using Sholto.Data.Messaging;
using Sholto.Data.RekordboxImport;
using Sholto.Interface.MainUI.ViewModels.RekordboxImport;

namespace Sholto.Interface.MainUI.Tests.RekordboxImport;

/// <summary>The rekordbox import modal's view model: the App's one state event drives the line, the bar, the chips,
/// the not-found list and whether the modal is open.</summary>
public class RekordboxImportViewModelTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly RekordboxImportViewModel _vm;
    private readonly List<string> _toasts = [];

    public RekordboxImportViewModelTests()
    {
        _vm = new RekordboxImportViewModel(_bus);
        _vm.Finished += _toasts.Add;
    }

    private static RekordboxImportReport Report(params string[] notFound) => new(
        SongsInFile: 1204 + notFound.Length,
        SongsMatched: 1204,
        NotFound: notFound,
        HotCuesAdded: 3100,
        MemoryCuesAdded: 420,
        SavedLoopsAdded: 57,
        CuePointsSet: 900,
        GridsImported: 1100,
        GridsSkipped: 12,
        RatingsSet: 640,
        CratesCreated: 30,
        CratesUpdated: 8,
        CrateSongsAdded: 2000);

    private void Publish(RekordboxImportPhase phase, int done = 0, int total = 0, RekordboxImportReport? report = null, string? error = null) =>
        _bus.Publish(new RekordboxImportChanged(phase, done, total, report, error));

    [Fact]
    public void It_starts_closed_and_idle_keeps_it_closed()
    {
        Assert.False(_vm.IsOpen);

        Publish(RekordboxImportPhase.Idle);

        Assert.False(_vm.IsOpen);
    }

    [Fact]
    public void Reading_opens_it_with_one_line_and_an_indeterminate_bar()
    {
        Publish(RekordboxImportPhase.Reading);

        Assert.True(_vm.IsOpen);
        Assert.True(_vm.IsWorking);
        Assert.True(_vm.IsIndeterminate);
        Assert.Equal("Reading your collection…", _vm.StatusLine);
        Assert.False(_vm.IsFinished);
        Assert.False(_vm.IsFailed);
    }

    [Fact]
    public void Matching_says_it_is_finding_songs()
    {
        Publish(RekordboxImportPhase.Reading);
        Publish(RekordboxImportPhase.Matching);

        Assert.Equal("Finding your songs…", _vm.StatusLine);
        Assert.True(_vm.IsIndeterminate);
    }

    [Fact]
    public void Writing_shows_the_count_and_a_determinate_bar()
    {
        Publish(RekordboxImportPhase.Writing, 600, 1204);

        Assert.True(_vm.IsOpen);
        Assert.True(_vm.IsWorking);
        Assert.False(_vm.IsIndeterminate);
        Assert.Equal("Saving cues and grids · 600 of 1,204", _vm.StatusLine);
        Assert.Equal(600, _vm.ProgressValue);
        Assert.Equal(1204, _vm.ProgressMaximum);
    }

    [Fact]
    public void Writing_progress_raises_the_bound_properties()
    {
        var changed = new List<string?>();
        _vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Publish(RekordboxImportPhase.Writing, 1, 10);

        Assert.Contains(nameof(_vm.StatusLine), changed);
        Assert.Contains(nameof(_vm.ProgressValue), changed);
        Assert.Contains(nameof(_vm.IsOpen), changed);
    }

    [Fact]
    public void Finished_builds_the_chips_with_the_right_counts()
    {
        Publish(RekordboxImportPhase.Reading);
        Publish(RekordboxImportPhase.Finished, report: Report("/a.mp3", "/b.mp3"));

        Assert.True(_vm.IsFinished);
        Assert.False(_vm.IsWorking);
        var counts = _vm.Stats.ToDictionary(s => s.Title, s => s.Count);
        Assert.Equal(
            new Dictionary<string, int>
            {
                ["Songs found"] = 1204,
                ["Songs not found"] = 2,
                ["Hot cues"] = 3100,
                ["Memory cues"] = 420,
                ["Saved loops"] = 57,
                ["Beatgrids"] = 1100,
                ["Playlists"] = 38,
                ["Ratings"] = 640,
            },
            counts);
        Assert.Equal("1,204", _vm.Stats[0].CountText);
        Assert.All(_vm.Stats, s => Assert.False(string.IsNullOrEmpty(s.IconKey)));
    }

    [Fact]
    public void Finished_lists_the_songs_not_found()
    {
        Publish(RekordboxImportPhase.Finished, report: Report("/a.mp3", "/b.mp3"));

        Assert.True(_vm.HasNotFound);
        Assert.Equal(["/a.mp3", "/b.mp3"], _vm.NotFound);
    }

    [Fact]
    public void Finished_with_every_song_found_has_no_list()
    {
        Publish(RekordboxImportPhase.Finished, report: Report());

        Assert.False(_vm.HasNotFound);
        Assert.Empty(_vm.NotFound);
    }

    [Fact]
    public void Copy_list_joins_the_songs_not_found_with_newlines()
    {
        Publish(RekordboxImportPhase.Finished, report: Report("/music/a.mp3", "/music/b.flac", "/c.wav"));

        Assert.Equal("/music/a.mp3\n/music/b.flac\n/c.wav", _vm.NotFoundText);
    }

    [Fact]
    public void Finished_raises_the_toast_text_once()
    {
        Publish(RekordboxImportPhase.Writing, 1204, 1204);
        Publish(RekordboxImportPhase.Finished, report: Report());

        Assert.Equal(["rekordbox: 1,204 songs · 38 playlists"], _toasts);
    }

    [Fact]
    public void A_single_song_and_playlist_read_in_the_singular()
    {
        Publish(RekordboxImportPhase.Finished, report: Report() with { SongsMatched = 1, CratesCreated = 1, CratesUpdated = 0 });

        Assert.Equal(["rekordbox: 1 song · 1 playlist"], _toasts);
    }

    [Fact]
    public void Failed_shows_the_error()
    {
        Publish(RekordboxImportPhase.Reading);
        Publish(RekordboxImportPhase.Failed, error: "That file is not a rekordbox collection.");

        Assert.True(_vm.IsOpen);
        Assert.True(_vm.IsFailed);
        Assert.False(_vm.IsWorking);
        Assert.False(_vm.IsFinished);
        Assert.Equal("That file is not a rekordbox collection.", _vm.ErrorText);
        Assert.Empty(_toasts);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Close_and_dismiss_both_close_it(bool dismiss)
    {
        Publish(RekordboxImportPhase.Finished, report: Report());

        if (dismiss) _vm.Dismiss();
        else _vm.Close();

        Assert.False(_vm.IsOpen);
    }

    [Theory]
    [InlineData(RekordboxImportPhase.Writing)]    // the same run goes on
    [InlineData(RekordboxImportPhase.Finished)]   // the same ending is repeated
    public void It_stays_closed_until_another_run(RekordboxImportPhase closedAt)
    {
        var report = Report();
        Publish(closedAt, 1, 10, closedAt == RekordboxImportPhase.Finished ? report : null);
        _vm.Close();

        if (closedAt == RekordboxImportPhase.Writing) Publish(RekordboxImportPhase.Writing, 2, 10);
        Publish(RekordboxImportPhase.Finished, 1, 10, report);

        Assert.False(_vm.IsOpen);
        Assert.True(_vm.IsFinished);
        Assert.Single(_toasts);
    }

    [Theory]
    [InlineData(RekordboxImportPhase.Finished, null, RekordboxImportPhase.Reading, null, "Reading your collection…")]
    [InlineData(RekordboxImportPhase.Failed, "first", RekordboxImportPhase.Failed, "second", "")]
    public void The_next_run_or_a_second_failure_opens_it_again(
        RekordboxImportPhase ending, string? endingError, RekordboxImportPhase next, string? nextError, string statusLine)
    {
        Publish(ending, report: ending == RekordboxImportPhase.Finished ? Report() : null, error: endingError);
        _vm.Close();

        Publish(next, error: nextError);

        Assert.True(_vm.IsOpen);
        Assert.Equal(statusLine, _vm.StatusLine);
        Assert.Equal(nextError ?? "", _vm.ErrorText);
    }

    [Fact]
    public void The_modal_is_titled_and_has_one_close_button()
    {
        Assert.Equal("Import from rekordbox", _vm.Title);
        Assert.Equal("Close", _vm.Buttons.Dismiss);
        Assert.Null(_vm.Buttons.Primary);
        Assert.Null(_vm.Buttons.Back);
    }
}
