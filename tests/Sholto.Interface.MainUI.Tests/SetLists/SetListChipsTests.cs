using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>The counts in the set's header.</summary>
public class SetListChipsTests
{
    private readonly DemoSet _demo = new();

    [Fact]
    public void A_ready_set_counts_songs_joins_and_time_and_nothing_else()
    {
        var chips = new SetListChips(_demo.With("Set", JoinState.Ready, JoinState.Ready));

        Assert.Equal(3, chips.Songs);
        Assert.Equal("2/2", chips.JoinsText);
        Assert.Equal("42:10", chips.Time);
        Assert.False(chips.HasTempo || chips.HasAnalyse || chips.HasCheck || chips.HasMissing);
    }

    [Fact]
    public void Joins_are_counted_by_what_they_lack()
    {
        var chips = new SetListChips(_demo.With("Set", JoinState.Ready, JoinState.TempoTooFar, JoinState.NeedsCheck, JoinState.PastEnd,
            JoinState.Overlaps, JoinState.Unplanned));

        Assert.Equal("1/6", chips.JoinsText);
        Assert.Equal(1, chips.Tempo);
        Assert.Equal(3, chips.Check);
    }

    [Fact]
    public void One_unanalysed_and_one_missing_song_count_once_each_though_each_spoils_two_joins()
    {
        var set = _demo.With("Set", JoinState.NeedsAnalysis, JoinState.NeedsAnalysis, JoinState.SongMissing, JoinState.SongMissing);
        var songs = set.Songs.ToArray();
        songs[1] = songs[1] with { Song = songs[1].Song with { State = SongProfileState.NeedsAnalysis } };
        songs[3] = songs[3] with { Song = songs[3].Song with { State = SongProfileState.FileMissing } };

        var chips = new SetListChips(set with { Songs = songs });

        Assert.Equal(1, chips.Analyse);
        Assert.Equal(1, chips.Missing);
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(65.4, "1:05")]
    [InlineData(3599.6, "1:00:00")]
    [InlineData(3730, "1:02:10")]
    public void Time_grows_hours_when_it_needs_them(double seconds, string shown) =>
        Assert.Equal(shown, new SetListChips(_demo.With("Set") with { PlayedSeconds = seconds }).Time);

    [Fact]
    public void One_song_alone_has_no_joins_to_count() => Assert.False(new SetListChips(_demo.With("Set")).HasJoins);
}
