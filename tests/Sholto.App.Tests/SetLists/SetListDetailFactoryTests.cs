using Sholto.App.Library.SetLists;
using Sholto.Data.Cues;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;
using Xunit;

namespace Sholto.App.Tests.SetLists;

public class SetListDetailFactoryTests
{
    private readonly HarbourFriday _set = new();

    private SongProfile A => _set.PressureSystems;
    private SongProfile B => _set.LowTide;
    private SongProfile C => _set.GlassHarbour;

    private SetJoin JoinOf(SongProfile from, SongProfile to, int fromBar = 152, int toBar = 16) =>
        _set.Read(_set.Set([A, B], _set.Join(0, A, B, fromBar, toBar)), from, to).Songs[0].ToNext!;

    [Fact]
    public void The_worked_example_adds_up()
    {
        var set = _set.Set([A, B, C], _set.Join(0, A, B, 152, 16), _set.Join(1, B, C, 160, 0));

        var detail = _set.Read(set, A, B, C);

        Assert.Equal((set.Id, "Harbour Friday", 2, set.UpdatedAt), (detail.Id, detail.Name, detail.Revision, detail.UpdatedAt));
        Assert.Equal(set.Entries.Select(entry => entry.Id), detail.Songs.Select(song => song.EntryId));
        Assert.Equal([A, B, C], detail.Songs.Select(song => song.Song));
        var first = detail.Songs[0].ToNext!;
        Assert.Equal((_set.Entry(0), _set.Entry(1), JoinState.Ready), (first.FromEntryId, first.ToEntryId, first.State));
        Assert.Equal((152, 16, 16, _set.Settings(TransitionLength.Sixteen), "note"), (first.FromBar, first.ToBar, first.LengthBars, first.Settings, first.Note));
        Assert.Equal(-0.40, first.TempoChangePercent!.Value, 2);
        Assert.True(first.LeavesOnPhraseLine);
        Assert.True(first.EntersOnPhraseLine);
        Assert.Null(first.VocalsOverlap);
        Assert.Equal(JoinState.Ready, detail.Songs[1].ToNext!.State);
        Assert.Equal(-0.40, detail.Songs[1].ToNext!.TempoChangePercent!.Value, 2);
        Assert.Null(detail.Songs[2].ToNext);
        Assert.Equal(925.1, detail.PlayedSeconds, 0.1);
        Assert.Equal(0, detail.SeparatedJoins);
    }

    [Fact]
    public void Joins_of_songs_no_longer_neighbours_are_counted_not_shown()
    {
        var set = _set.Set([A, B, C], _set.Join(0, A, B, 152, 16), _set.Join(1, B, C, 160, 0));
        var swapped = set with { Entries = [set.Entries[0], set.Entries[2], set.Entries[1]] };

        var detail = _set.Read(swapped, A, B, C);

        Assert.Equal(2, detail.SeparatedJoins);
        Assert.Equal([JoinState.Unplanned, JoinState.Unplanned], detail.Songs.Take(2).Select(song => song.ToNext!.State));
        Assert.All(detail.Songs.Take(2), song => Assert.Equal(0, song.ToNext!.LengthBars));
        Assert.Equal(184 * 240 / 124.0 + 184 * 240 / 125.0 + 192 * 240 / 124.5, detail.PlayedSeconds, 0.001);
    }

    [Fact]
    public void A_missing_song_beats_one_that_needs_analysis_which_beats_unplanned()
    {
        var missing = A with { State = SongProfileState.FileMissing };
        var bare = new SongProfile(B.TrackId, SongProfileState.NeedsAnalysis);
        var unplanned = _set.Set([A, B]);

        Assert.Equal(JoinState.SongMissing, _set.Read(unplanned, missing, bare).Songs[0].ToNext!.State);
        Assert.Equal(JoinState.NeedsAnalysis, _set.Read(unplanned, A, bare).Songs[0].ToNext!.State);
        Assert.Equal(JoinState.Unplanned, _set.Read(unplanned, A, B).Songs[0].ToNext!.State);
        Assert.Equal(JoinState.SongMissing, JoinOf(missing, bare).State);
        Assert.Equal(JoinState.NeedsAnalysis, JoinOf(A, bare).State);
    }

    [Fact]
    public void A_join_whose_song_needs_analysis_keeps_its_plan_and_says_nothing_it_cannot_know()
    {
        var join = JoinOf(A, new SongProfile(B.TrackId, SongProfileState.Analyzing));

        Assert.Equal((152, 16, 16, "note"), (join.FromBar, join.ToBar, join.LengthBars, join.Note));
        Assert.Null(join.TempoChangePercent);
        Assert.False(join.LeavesOnPhraseLine);
    }

    [Fact]
    public void A_check_beats_past_the_end_which_beats_the_tempo()
    {
        var far = B with { Bpm = 140, BarPeriodSec = 240 / 140.0 };
        StoredSetJoin Past(SongProfile to) => _set.Join(0, A, to, 180, 16);

        Assert.Equal(JoinState.NeedsCheck, _set.Read(_set.Set([A, B], Past(B)), A, far).Songs[0].ToNext!.State);
        Assert.Equal(JoinState.PastEnd, _set.Read(_set.Set([A, B], Past(far)), A, far).Songs[0].ToNext!.State);
        Assert.Equal(JoinState.TempoTooFar, _set.Read(_set.Set([A, B], _set.Join(0, A, far, 152, 16)), A, far).Songs[0].ToNext!.State);
    }

    [Theory]
    [InlineData(31, 16, JoinState.Overlaps)]
    [InlineData(32, 16, JoinState.Ready)]
    [InlineData(31, 300, JoinState.PastEnd)]   // past the end is worse than overlapping
    public void Leaving_before_the_join_in_has_finished_overlaps(int leaveBar, int enterBar, JoinState expected)
    {
        var set = _set.Set([A, B, C], _set.Join(0, A, B, 152, 16), _set.Join(1, B, C, leaveBar, enterBar));

        var detail = _set.Read(set, A, B, C);

        Assert.Equal(JoinState.Ready, detail.Songs[0].ToNext!.State);
        Assert.Equal(expected, detail.Songs[1].ToNext!.State);
    }

    [Fact]
    public void An_overlap_beats_a_tempo_too_far()
    {
        var far = C with { Bpm = 140, BarPeriodSec = 240 / 140.0 };
        var set = _set.Set([A, B, far], _set.Join(0, A, B, 152, 16), _set.Join(1, B, far, 20, 0));

        Assert.Equal(JoinState.Overlaps, _set.Read(set, A, B, far).Songs[1].ToNext!.State);
    }

    [Theory]
    [InlineData(118.0, JoinState.Ready)]         // +5.1%
    [InlineData(116.0, JoinState.TempoTooFar)]   // +6.9%
    [InlineData(131.0, JoinState.Ready)]         // -5.3%
    [InlineData(133.0, JoinState.TempoTooFar)]   // -6.8%
    public void The_tempo_may_change_by_six_percent_either_way(double bpm, JoinState expected)
    {
        var to = B with { Bpm = bpm, BarPeriodSec = 240 / bpm };

        Assert.Equal(expected, _set.Read(_set.Set([A, to], _set.Join(0, A, to, 152, 16)), A, to).Songs[0].ToNext!.State);
    }

    [Theory]
    [InlineData(156, 20, true)]     // both on window bar 4
    [InlineData(156, 21, false)]    // bar 4 against bar 5
    [InlineData(168, 32, false)]    // both on the bar after the window
    public void Vocals_overlap_when_both_sing_on_the_same_window_bar(int fromVocal, int toVocal, bool expected)
    {
        var from = A with { VocalBars = [new BarSpan(fromVocal, 1)] };
        var to = B with { VocalBars = [new BarSpan(toVocal, 1)] };

        Assert.Equal(expected, JoinOf(from, to).VocalsOverlap);
    }

    [Fact]
    public void Vocals_not_known_on_one_side_are_not_known_for_the_join()
    {
        var sings = A with { VocalBars = [new BarSpan(150, 20)] };

        Assert.Null(JoinOf(sings, B).VocalsOverlap);
        Assert.False(JoinOf(sings, B with { VocalBars = [] }).VocalsOverlap);
    }

    [Fact]
    public void Phrase_lines_count_from_the_songs_own_phase_bar()
    {
        var join = JoinOf(A with { PhraseGrid = new DeckPhraseGrid(4, 8) }, B, fromBar: 156, toBar: 12);

        Assert.True(join.LeavesOnPhraseLine);
        Assert.False(join.EntersOnPhraseLine);
        Assert.False(JoinOf(A with { PhraseGrid = default }, B).LeavesOnPhraseLine);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_song_the_library_does_not_know_is_missing_under_its_stored_name(bool profiled)
    {
        var set = _set.Set([A, B]);
        var detail = profiled ? _set.Read(set, A, new SongProfile(B.TrackId, SongProfileState.Unknown)) : _set.Read(set, A);

        var song = detail.Songs[1].Song;
        Assert.Equal((B.TrackId, SongProfileState.FileMissing), (song.TrackId, song.State));
        Assert.Equal(("/stored/Low Tide", "Low Tide", "stored artist", 300.0), (song.FilePath, song.Title, song.Artist, song.DurationSec));
        Assert.Equal(184 * 240 / 124.0 + 300, detail.PlayedSeconds, 0.001);
    }

    [Fact]
    public void A_song_may_follow_itself()
    {
        var set = _set.Set([A, A, A], _set.Join(0, A, A, 152, 16), _set.Join(1, A, A, 100, 0));

        var detail = _set.Read(set, A);

        Assert.Equal([(152, JoinState.Ready), (100, JoinState.Ready)], detail.Songs.Take(2).Select(song => (song.ToNext!.FromBar, song.ToNext.State)));
        Assert.Equal(0, detail.Songs[0].ToNext!.TempoChangePercent);
        Assert.Equal((152 + 84 + 184) * 240 / 124.0, detail.PlayedSeconds, 0.001);
    }

    [Fact]
    public void The_half_or_double_choice_corrects_the_number_not_the_speed()
    {
        var halved = A with { BpmMultiplier = 0.5 };
        var halvedNext = B with { BpmMultiplier = 0.5 };

        Assert.Equal(184 * 240 / 124.0, _set.Read(_set.Set([halved]), halved).PlayedSeconds, 0.001);
        Assert.Equal(JoinState.Ready, JoinOf(halved, halvedNext).State);
        Assert.Equal(-0.40, JoinOf(halved, halvedNext).TempoChangePercent!.Value, 2);
    }

    /// <summary>The phrase transition refuses such a pair, so the set must not call it ready.</summary>
    [Fact]
    public void Songs_whose_corrections_differ_are_never_ready()
    {
        Assert.Equal(JoinState.TempoTooFar, JoinOf(A with { BpmMultiplier = 0.5 }, B).State);
        Assert.Equal(JoinState.TempoTooFar, JoinOf(A, B with { BpmMultiplier = 2 }).State);
        // The shown numbers would match here, 124 and 124.5, but the music would not: 62 against 124.5.
        var slow = A with { Bpm = 62, BarPeriodSec = 240 / 62.0, BpmMultiplier = 2 };
        Assert.Equal(JoinState.TempoTooFar, _set.Read(_set.Set([slow, B], _set.Join(0, slow, B, 152, 16)), slow, B).Songs[0].ToNext!.State);
    }

    [Fact]
    public void One_song_plays_from_start_to_end_and_joins_nothing()
    {
        var detail = _set.Read(_set.Set([A]), A);

        Assert.Null(Assert.Single(detail.Songs).ToNext);
        Assert.Equal(184 * 240 / 124.0, detail.PlayedSeconds, 0.001);
    }

    [Fact]
    public void An_empty_set_is_empty()
    {
        var detail = _set.Read(_set.Set([]));

        Assert.Empty(detail.Songs);
        Assert.Equal((0.0, 0), (detail.PlayedSeconds, detail.SeparatedJoins));
    }
}
