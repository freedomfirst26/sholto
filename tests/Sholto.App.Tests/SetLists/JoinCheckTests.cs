using Sholto.App.SetLists;
using Sholto.Data.Decks;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;
using Xunit;

namespace Sholto.App.Tests.SetLists;

public class JoinCheckTests
{
    private readonly HarbourFriday _set = new();
    private readonly double _bar = 240 / 124.0;

    private JoinReading ReadWith(SongProfile from) =>
        _set.Check().Read(_set.Join(0, _set.PressureSystems, _set.LowTide, 152, 16), from, _set.LowTide);

    private string? Problem(int fromBar = 152, int toBar = 16, int length = 16, string note = "", bool clear = false,
        SongProfile? from = null, SongProfile? to = null) =>
        _set.Check().Problem(new SetJoinDraft(_set.Entry(0), clear, fromBar, toBar, _set.Settings((TransitionLength)length), note),
            from ?? _set.PressureSystems, to ?? _set.LowTide);

    [Theory]
    [InlineData(0)]
    [InlineData(0.030)]
    [InlineData(-0.030)]
    public void A_small_grid_nudge_keeps_the_bar(double nudgeSec)
    {
        var outgoing = _set.PressureSystems;

        Assert.Equal(new JoinReading(152, 16, 16, JoinState.Ready), ReadWith(outgoing with { FirstDownbeatSec = outgoing.FirstDownbeatSec + nudgeSec }));
    }

    [Theory]
    [InlineData(1, 151)]
    [InlineData(-1, 153)]
    public void A_first_downbeat_moved_by_a_whole_bar_moves_the_bar_with_the_music(int bars, int expected)
    {
        var outgoing = _set.PressureSystems;

        Assert.Equal(new JoinReading(expected, 16, 16, JoinState.Ready), ReadWith(outgoing with { FirstDownbeatSec = outgoing.FirstDownbeatSec + bars * _bar }));
    }

    [Theory]
    [InlineData(0.25, JoinState.Ready)]        // one beat is inside the tolerance
    [InlineData(0.5, JoinState.NeedsCheck)]
    [InlineData(-0.5, JoinState.NeedsCheck)]
    public void A_first_downbeat_moved_by_two_beats_needs_a_check(double bars, JoinState expected)
    {
        var outgoing = _set.PressureSystems;

        Assert.Equal(new JoinReading(152, 16, 16, expected), ReadWith(outgoing with { FirstDownbeatSec = outgoing.FirstDownbeatSec + bars * _bar }));
    }

    [Fact]
    public void A_moved_grid_on_the_incoming_side_keeps_both_saved_bars()
    {
        var to = _set.LowTide with { FirstDownbeatSec = _set.LowTide.FirstDownbeatSec + 1 };
        var from = _set.PressureSystems with { FirstDownbeatSec = _set.PressureSystems.FirstDownbeatSec + _bar };

        var reading = _set.Check().Read(_set.Join(0, _set.PressureSystems, _set.LowTide, 152, 16), from, to);

        Assert.Equal(new JoinReading(152, 16, 16, JoinState.NeedsCheck), reading);
    }

    [Fact]
    public void A_changed_tempo_needs_a_check_even_where_the_bar_still_fits()
    {
        var join = _set.Join(0, _set.PressureSystems, _set.LowTide, 0, 16);

        var reading = _set.Check().Read(join, _set.PressureSystems with { Bpm = 125, BarPeriodSec = 240 / 125.0 }, _set.LowTide);

        Assert.Equal(JoinState.NeedsCheck, reading.State);
    }

    [Fact]
    public void A_bar_that_would_fall_before_the_first_downbeat_needs_a_check()
    {
        var join = _set.Join(0, _set.PressureSystems, _set.LowTide, 152, 0);
        var to = _set.LowTide with { FirstDownbeatSec = _set.LowTide.FirstDownbeatSec + _set.LowTide.BarPeriodSec };

        Assert.Equal(new JoinReading(152, 0, 16, JoinState.NeedsCheck), _set.Check().Read(join, _set.PressureSystems, to));
    }

    [Theory]
    [InlineData(168, 176, JoinState.Ready)]
    [InlineData(169, 176, JoinState.PastEnd)]
    [InlineData(168, 177, JoinState.PastEnd)]
    public void Either_side_may_run_to_its_last_bar_but_not_past_it(int fromBar, int toBar, JoinState expected)
    {
        var reading = _set.Check().Read(_set.Join(0, _set.PressureSystems, _set.LowTide, fromBar, toBar), _set.PressureSystems, _set.LowTide);

        Assert.Equal(new JoinReading(fromBar, toBar, 16, expected), reading);
    }

    [Theory]
    [InlineData(SongProfileState.FileMissing, JoinState.SongMissing)]
    [InlineData(SongProfileState.Unknown, JoinState.SongMissing)]
    [InlineData(SongProfileState.NeedsAnalysis, JoinState.NeedsAnalysis)]
    [InlineData(SongProfileState.Analyzing, JoinState.NeedsAnalysis)]
    [InlineData(SongProfileState.Failed, JoinState.NeedsAnalysis)]
    public void A_song_without_a_grid_keeps_the_saved_bars(SongProfileState song, JoinState expected)
    {
        Assert.Equal(new JoinReading(152, 16, 16, expected), ReadWith(new SongProfile(_set.PressureSystems.TrackId, song)));
    }

    [Fact]
    public void A_good_draft_has_no_problem() => Assert.Null(Problem());

    [Fact]
    public void Clearing_a_join_ignores_the_rest() =>
        Assert.Null(Problem(fromBar: -1, length: 0, clear: true, from: new SongProfile(Guid.NewGuid(), SongProfileState.NeedsAnalysis)));

    [Fact]
    public void Past_the_end_names_the_song_and_the_numbers()
    {
        Assert.Equal("Pressure Systems has 184 bars; leaving at 180 over 16 bars runs past its end", Problem(fromBar: 180));
        Assert.Equal("Low Tide has 192 bars; entering at 180 over 16 bars runs past its end", Problem(toBar: 180));
        Assert.Contains("runs past its end", Problem(fromBar: int.MaxValue));
    }

    [Theory]
    [InlineData(0, true)]    // auto
    [InlineData(4, true)]
    [InlineData(32, true)]
    [InlineData(1, false)]
    [InlineData(64, false)]
    public void The_length_is_one_a_transition_can_have(int length, bool allowed)
    {
        var problem = Problem(fromBar: 96, length: length);

        if (allowed) Assert.Null(problem);
        else Assert.Equal($"Pressure Systems to Low Tide: a join is 4, 8, 16 or 32 bars long, or auto; not {length}", problem);
    }

    [Theory]
    [InlineData(168, 16)]   // the outro and the intro both have 16 bars left
    [InlineData(152, 8)]    // the drop has 8 left, the intro 16
    public void Auto_reads_as_the_length_that_fits(int fromBar, int length)
    {
        var from = _set.PressureSystems with { Sections = [new(DeckSectionKind.Drop, 0, 160, 10), new(DeckSectionKind.Outro, 160, 24, 5)] };
        var to = _set.LowTide with { Sections = [new(DeckSectionKind.Intro, 0, 32, 5), new(DeckSectionKind.Drop, 32, 160, 10)] };

        var reading = _set.Check().Read(_set.Join(0, from, to, fromBar, 16, length: 0), from, to);

        Assert.Equal(new JoinReading(fromBar, 16, length, JoinState.Ready), reading);
    }

    [Fact]
    public void Negative_bars_are_refused()
    {
        Assert.Equal("Pressure Systems: leaving at bar -1; bars count from 0", Problem(fromBar: -1));
        Assert.Equal("Low Tide: entering at bar -8; bars count from 0", Problem(toBar: -8));
    }

    [Fact]
    public void A_note_may_have_200_characters()
    {
        Assert.Null(Problem(note: new string('x', 200)));
        Assert.Equal("Pressure Systems to Low Tide: the note has 201 characters; 200 is the most", Problem(note: new string('x', 201)));
    }

    [Theory]
    [InlineData(SongProfileState.NeedsAnalysis)]
    [InlineData(SongProfileState.Analyzing)]
    [InlineData(SongProfileState.Failed)]
    public void A_song_without_analysis_is_refused_on_either_side(SongProfileState state)
    {
        const string expected = "Afterimage has no analysis; analyse it first with analyze_songs";
        var afterimage = new SongProfile(Guid.NewGuid(), state) { Title = "Afterimage" };

        Assert.Equal(expected, Problem(from: afterimage));
        Assert.Equal(expected, Problem(to: afterimage));
    }

    [Fact]
    public void A_missing_song_is_refused_and_one_without_a_title_is_named_by_its_id()
    {
        var id = Guid.NewGuid();

        Assert.Equal($"song {id}: the song's file is missing", Problem(to: new SongProfile(id, SongProfileState.Unknown)));
    }
}
