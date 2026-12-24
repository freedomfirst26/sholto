using Microsoft.Extensions.Options;
using Sholto.App.Library.SetLists;
using Sholto.App.SetLists;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.SetLists;

public class SetListEditorTests
{
    private readonly TransitionSettings _settings = new(TransitionLength.Sixteen, TransitionStemMove.Ride,
        new TransitionDeckSettings(true, false, true), new TransitionDeckSettings(true, true, false));
    private readonly Origin _origin = new("test", "test", "test");
    private readonly DateTime _created = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private readonly DateTime _now = new(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);
    private readonly Guid _songA = Guid.NewGuid(), _songB = Guid.NewGuid(), _songC = Guid.NewGuid();
    private readonly Guid _e1 = Guid.NewGuid(), _e2 = Guid.NewGuid(), _e3 = Guid.NewGuid();
    private readonly SetListEditor _editor = new(new FixedJoinCheck(badBar: 999), Options.Create(new SetListOptions()));

    [Fact]
    public void A_new_set_has_a_trimmed_name_revision_one_and_a_place_per_song()
    {
        var set = Saved(null, Save("  Harbour Friday ", New(_songA), New(_songA)));

        Assert.Equal(("Harbour Friday", 1, _now, _now), (set.Name, set.Revision, set.CreatedAt, set.UpdatedAt));
        Assert.Equal([_songA, _songA], set.Entries.Select(entry => entry.TrackId));
        Assert.NotEqual(set.Entries[0].Id, set.Entries[1].Id);
        Assert.NotEqual(Guid.Empty, set.Id);
    }

    [Fact]
    public void A_new_set_needs_a_name_and_a_song()
    {
        Assert.Equal("a set list needs a name", Problem(null, Save(null, New(_songA))));
        Assert.Equal("a set list needs a name", Problem(null, Save("   ", New(_songA))));
        Assert.Equal("a new set list needs at least one song", Problem(null, Save("Friday")));
        Assert.Equal("a new set list needs at least one song", Problem(null, Rename("Friday")));
    }

    [Fact]
    public void A_name_of_100_characters_is_the_longest()
    {
        Saved(null, Save(new string('x', 100), New(_songA)));
        Assert.Contains("at most 100 characters", Problem(null, Save(new string('x', 101), New(_songA))));
    }

    [Fact]
    public void A_hundred_songs_fit_and_a_hundred_and_one_are_refused()
    {
        Saved(null, Save("Long", Enumerable.Repeat(New(_songA), 100).ToArray()));
        Assert.Contains("at most 100 songs", Problem(null, Save("Long", Enumerable.Repeat(New(_songA), 101).ToArray())));
    }

    [Fact]
    public void Forgotten_entry_ids_keep_both_joins()
    {
        var current = Current();

        var set = Saved(current, Save(null, New(_songA), New(_songB), New(_songC)));

        Assert.Equal([_e1, _e2, _e3], set.Entries.Select(entry => entry.Id));
        Assert.Equal(current.Joins, set.Joins);
        Assert.Equal((current.Name, 5, _created, _now), (set.Name, set.Revision, set.CreatedAt, set.UpdatedAt));
    }

    [Fact]
    public void The_same_song_twice_claims_its_places_in_order()
    {
        var current = Current() with { Entries = [Entry(_e1, _songA), Entry(_e2, _songB), Entry(_e3, _songA)] };

        var set = Saved(current, Save(null, New(_songA), New(_songA), New(_songA)));

        Assert.Equal([_e1, _e3], set.Entries.Take(2).Select(entry => entry.Id));
        Assert.DoesNotContain(set.Entries[2].Id, new[] { _e1, _e2, _e3 });
    }

    [Fact]
    public void A_song_without_an_id_never_claims_a_place_named_further_down()
    {
        var set = Saved(Current(), Save(null, New(_songA), new SetSongDraft(_songA, _e1)));

        Assert.NotEqual(_e1, set.Entries[0].Id);
        Assert.Equal(_e1, set.Entries[1].Id);
    }

    [Fact]
    public void An_entry_id_that_is_foreign_repeated_or_for_another_song_is_refused()
    {
        Assert.StartsWith("song 2: there is no place", Problem(Current(), Save(null, New(_songA), new SetSongDraft(_songB, Guid.NewGuid()))));
        Assert.Contains("given twice", Problem(Current(), Save(null, new SetSongDraft(_songA, _e1), new SetSongDraft(_songA, _e1))));
        Assert.Contains("holds another song", Problem(Current(), Save(null, new SetSongDraft(_songB, _e1))));
        Assert.StartsWith("song 1: there is no place", Problem(null, Save("New", new SetSongDraft(_songA, _e1))));
    }

    [Fact]
    public void Separated_songs_keep_their_joins_and_a_removed_song_takes_its_joins_along()
    {
        var current = Current();

        Assert.Equal(current.Joins, Saved(current, Save(null, New(_songA), New(_songC), New(_songB))).Joins);
        Assert.Equal([current.Joins[0]], Saved(current, Save(null, New(_songA), New(_songB))).Joins);
    }

    [Fact]
    public void A_rename_keeps_the_songs_and_an_edit_without_either_is_refused()
    {
        var current = Current();

        var set = Saved(current, Rename("Saturday"));

        Assert.Equal("Saturday", set.Name);
        Assert.Equal(current.Entries, set.Entries);
        Assert.Equal(current.Joins, set.Joins);
        Assert.Contains("nothing to change", Problem(current, Rename(null)));
    }

    [Fact]
    public void A_join_is_saved_with_the_seconds_and_tempo_of_its_bars()
    {
        var outcome = Join(Current(), Draft(_e1, 152) with { ToBar = 16, Note = " easy " });

        var join = Assert.Single(outcome.Next!.Joins, join => join.FromEntryId == _e1);
        Assert.Equal(new StoredSetJoin(_e1, _e2, 152, 16, _settings, 0.5 + 152 * 2, 0.25 + 16 * 1.9, 120, 126, "easy"), join);
        Assert.Equal(2, outcome.Next.Joins.Count);
        Assert.Equal((5, _now), (outcome.Next.Revision, outcome.Next.UpdatedAt));
    }

    [Fact]
    public void Clear_removes_the_join_to_the_next_song_only()
    {
        var current = Current();

        var outcome = Join(current, new SetJoinDraft(_e1, true, 0, 0, default, ""));

        Assert.Equal([current.Joins[1]], outcome.Next!.Joins);
    }

    [Fact]
    public void A_new_join_leaves_a_sleeping_one_alone()
    {
        var current = Current() with { Entries = [Entry(_e1, _songA), Entry(_e3, _songC), Entry(_e2, _songB)] };

        Assert.Equal(3, Join(current, Draft(_e1, 100)).Next!.Joins.Count);
    }

    [Fact]
    public void One_bad_join_refuses_them_all_and_is_named_by_its_number()
    {
        var outcome = Join(Current(), Draft(_e1, 100), Draft(_e2, 999), Draft(_e3, 100));

        Assert.Equal(new SetEditOutcome(null, "join 2: runs past its end"), outcome);
    }

    [Fact]
    public void A_join_needs_a_place_in_the_set_with_a_song_after_it_named_once()
    {
        Assert.StartsWith("join 1: there is no place", Join(Current(), Draft(Guid.NewGuid(), 1)).Problem);
        Assert.Equal("join 1: the last song has no next song to join", Join(Current(), Draft(_e3, 1)).Problem);
        Assert.Equal("join 2: the same join is given twice", Join(Current(), Draft(_e1, 1), Draft(_e1, 2)).Problem);
        Assert.Contains("at most 200 characters", Join(Current(), Draft(_e1, 1) with { Note = new string('x', 201) }).Problem);
        Assert.Equal("give at least one join", Join(Current()).Problem);
    }

    [Fact]
    public void A_song_with_no_profile_is_judged_as_unknown()
    {
        var outcome = _editor.Join(Current(), new SetJoins(Guid.NewGuid(), Guid.NewGuid(), 4, [Draft(_e1, 1)], _origin),
            new Dictionary<Guid, SongProfile>(), _now);

        Assert.Equal("join 1: not analysed", outcome.Problem);
    }

    private StoredSetList Current() => new(Guid.NewGuid(), "Harbour Friday", 4, _created, _created,
        [Entry(_e1, _songA), Entry(_e2, _songB), Entry(_e3, _songC)],
        [new(_e1, _e2, 1, 2, _settings, 1, 2, 120, 126, ""), new(_e2, _e3, 3, 4, _settings, 3, 4, 126, 126, "")]);

    private StoredSetEntry Entry(Guid id, Guid trackId) => new(id, trackId, "/music/a.mp3", "A", "B", 300);

    private SetSongDraft New(Guid trackId) => new(trackId, Guid.Empty);

    private SetJoinDraft Draft(Guid from, int leaveBar) => new(from, false, leaveBar, 0, _settings, "");

    private SaveSetList Save(string? name, params SetSongDraft[] songs) => new(Guid.NewGuid(), Guid.Empty, 4, name, songs, _origin);

    private SaveSetList Rename(string? name) => new(Guid.NewGuid(), Guid.Empty, 4, name, null, _origin);

    private StoredSetList Saved(StoredSetList? current, SaveSetList command)
    {
        var outcome = _editor.Save(current, command, _now);
        Assert.Equal("", outcome.Problem);
        return outcome.Next!;
    }

    private string Problem(StoredSetList? current, SaveSetList command)
    {
        var outcome = _editor.Save(current, command, _now);
        Assert.Null(outcome.Next);
        return outcome.Problem;
    }

    private SetEditOutcome Join(StoredSetList current, params SetJoinDraft[] drafts) =>
        _editor.Join(current, new SetJoins(Guid.NewGuid(), current.Id, 4, drafts, _origin), new Dictionary<Guid, SongProfile>
        {
            [_songA] = new(_songA, SongProfileState.Ready) { FirstDownbeatSec = 0.5, BarPeriodSec = 2, Bpm = 120 },
            [_songB] = new(_songB, SongProfileState.Ready) { FirstDownbeatSec = 0.25, BarPeriodSec = 1.9, Bpm = 126 },
            [_songC] = new(_songC, SongProfileState.Ready) { FirstDownbeatSec = 0.25, BarPeriodSec = 1.9, Bpm = 126 },
        }, _now);
}
