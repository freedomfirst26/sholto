using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.SetLists;

public class SetListCommandsTests
{
    private readonly Guid _songA = Guid.NewGuid(), _songB = Guid.NewGuid(), _songC = Guid.NewGuid(), _songD = Guid.NewGuid();

    [Fact]
    public async Task A_new_set_is_answered_with_what_was_stored_then_announced()
    {
        var rig = new SetListCommandsRig();
        var request = Guid.NewGuid();

        rig.Send(c => c.Handle(new SaveSetList(request, Guid.Empty, 0, "Friday", [new(_songA, Guid.Empty)], rig.Origin)));

        var answer = await rig.NextAsync<SetListWriteFinished>();
        Assert.Equal((request, SetListWriteResult.Saved, ""), (answer.RequestId, answer.Result, answer.Problem));
        Assert.Equal(("Friday", 1), (answer.Detail!.Name, answer.Detail.Revision));
        Assert.Equal(new SetListsChanged(answer.Detail.Id, 1, false), await rig.NextAsync<SetListsChanged>());
    }

    [Fact]
    public async Task Two_saves_back_to_back_naming_the_same_revision_are_saved_then_stale()
    {
        var rig = new SetListCommandsRig();
        var set = await rig.CreateAsync("Friday", _songA);
        Guid first = Guid.NewGuid(), second = Guid.NewGuid();

        rig.Send(
            c => c.Handle(new SaveSetList(first, set.Id, 1, "One", null, rig.Origin)),
            c => c.Handle(new SaveSetList(second, set.Id, 1, "Two", null, rig.Origin)));

        var saved = await rig.NextAsync<SetListWriteFinished>();
        Assert.Equal((first, SetListWriteResult.Saved), (saved.RequestId, saved.Result));
        Assert.Equal(new SetListsChanged(set.Id, 2, false), await rig.NextAsync<SetListsChanged>());
        var stale = await rig.NextAsync<SetListWriteFinished>();
        Assert.Equal(new SetListWriteFinished(second, SetListWriteResult.Stale,
            "the set list changed since revision 1; read it again with get_set_list (now revision 2)", null), stale);
        Assert.Equal("One", (await rig.Store.FindAsync(set.Id))!.Name);
    }

    [Fact]
    public async Task An_edit_slipped_in_before_the_save_is_stale_too()
    {
        var rig = new SetListCommandsRig();
        var set = await rig.CreateAsync("Friday", _songA);
        var stored = (await rig.Store.FindAsync(set.Id))!;
        rig.Store.BeforeSave = () => rig.Store.Put(stored with { Revision = 7 });

        rig.Send(c => c.Handle(new SaveSetList(Guid.NewGuid(), set.Id, 1, "One", null, rig.Origin)));

        var answer = await rig.NextAsync<SetListWriteFinished>();
        Assert.Equal(SetListWriteResult.Stale, answer.Result);
        Assert.EndsWith("(now revision 7)", answer.Problem);
    }

    [Fact]
    public async Task Joins_are_saved_together_and_one_bad_one_saves_none()
    {
        var rig = new SetListCommandsRig(badBar: 180);
        var set = await rig.CreateAsync("Friday", _songA, _songB, _songC, _songD);
        SetJoinDraft Draft(int song, int bar) => new(set.Songs[song].EntryId, false, bar, 0, 16, JoinStyle.Blend, "");

        rig.Send(
            c => c.Handle(new SetJoins(Guid.NewGuid(), set.Id, 1, [Draft(0, 152), Draft(1, 180), Draft(2, 152)], rig.Origin)),
            c => c.Handle(new SetJoins(Guid.NewGuid(), set.Id, 1, [Draft(0, 152), Draft(1, 152)], rig.Origin)));

        var refused = await rig.NextAsync<SetListWriteFinished>();
        Assert.Equal((SetListWriteResult.Invalid, "join 2: runs past its end"), (refused.Result, refused.Problem));
        // The second write still finds revision 1, so the first saved nothing.
        Assert.Equal(SetListWriteResult.Saved, (await rig.NextAsync<SetListWriteFinished>()).Result);
        Assert.Equal(new SetListsChanged(set.Id, 2, false), await rig.NextAsync<SetListsChanged>());
        Assert.Equal([304.5, 304.5], (await rig.Store.FindAsync(set.Id))!.Joins.Select(join => join.FromSec));
    }

    [Fact]
    public async Task Delete_is_answered_deleted_once_and_not_found_after()
    {
        var rig = new SetListCommandsRig();
        var set = await rig.CreateAsync("Friday", _songA);

        rig.Send(
            c => c.Handle(new DeleteSetList(Guid.NewGuid(), set.Id, 3, rig.Origin)),
            c => c.Handle(new DeleteSetList(Guid.NewGuid(), set.Id, 1, rig.Origin)),
            c => c.Handle(new DeleteSetList(Guid.NewGuid(), set.Id, 1, rig.Origin)));

        Assert.EndsWith("(now revision 1)", (await rig.NextAsync<SetListWriteFinished>()).Problem);
        Assert.Equal(SetListWriteResult.Deleted, (await rig.NextAsync<SetListWriteFinished>()).Result);
        Assert.Equal(new SetListsChanged(set.Id, 1, true), await rig.NextAsync<SetListsChanged>());
        Assert.Equal(SetListWriteResult.NotFound, (await rig.NextAsync<SetListWriteFinished>()).Result);
    }

    [Fact]
    public async Task A_set_that_is_not_there_and_a_taken_name_are_told_apart()
    {
        var rig = new SetListCommandsRig();
        await rig.CreateAsync("Friday", _songA);

        rig.Send(
            c => c.Handle(new SaveSetList(Guid.NewGuid(), Guid.NewGuid(), 1, "Other", null, rig.Origin)),
            c => c.Handle(new SetJoins(Guid.NewGuid(), Guid.NewGuid(), 1, [], rig.Origin)),
            c => c.Handle(new SaveSetList(Guid.NewGuid(), Guid.Empty, 0, "friday", [new(_songA, Guid.Empty)], rig.Origin)));

        Assert.Equal(SetListWriteResult.NotFound, (await rig.NextAsync<SetListWriteFinished>()).Result);
        Assert.Equal(SetListWriteResult.NotFound, (await rig.NextAsync<SetListWriteFinished>()).Result);
        var taken = await rig.NextAsync<SetListWriteFinished>();
        Assert.Equal((SetListWriteResult.NameTaken, "there is already a set list called \"friday\""), (taken.Result, taken.Problem));
    }

    [Fact]
    public async Task A_song_the_library_does_not_know_is_invalid()
    {
        var rig = new SetListCommandsRig();
        rig.Store.SaveOutcome = SetListSaveOutcome.UnknownSong;

        rig.Send(c => c.Handle(new SaveSetList(Guid.NewGuid(), Guid.Empty, 0, "Friday", [new(_songA, Guid.Empty)], rig.Origin)));

        var answer = await rig.NextAsync<SetListWriteFinished>();
        Assert.Equal((SetListWriteResult.Invalid, "one of the songs is not in the library"), (answer.Result, answer.Problem));
    }

    [Fact]
    public async Task A_throwing_store_gives_exactly_one_answer_and_the_next_write_still_runs()
    {
        var rig = new SetListCommandsRig();
        rig.Store.NextSaveFailure = new IOException("disk full");
        Guid first = Guid.NewGuid(), second = Guid.NewGuid();

        rig.Send(
            c => c.Handle(new SaveSetList(first, Guid.Empty, 0, "One", [new(_songA, Guid.Empty)], rig.Origin)),
            c => c.Handle(new SaveSetList(second, Guid.Empty, 0, "Two", [new(_songA, Guid.Empty)], rig.Origin)));

        var failed = await rig.NextAsync<SetListWriteFinished>();
        Assert.Equal((first, SetListWriteResult.Failed), (failed.RequestId, failed.Result));
        Assert.Contains("disk full", Assert.Single(rig.Log.Lines).Message);
        // Had the failed write said anything more, it would come before this.
        var saved = await rig.NextAsync<SetListWriteFinished>();
        Assert.Equal((second, SetListWriteResult.Saved), (saved.RequestId, saved.Result));
    }

    [Fact]
    public async Task A_save_that_cannot_be_read_back_says_so_and_is_still_announced()
    {
        var rig = new SetListCommandsRig();
        var set = await rig.CreateAsync("Friday", _songA);
        rig.Reader.Failure = new IOException("gone");

        rig.Send(c => c.Handle(new SaveSetList(Guid.NewGuid(), set.Id, 1, "One", null, rig.Origin)));

        var answer = await rig.NextAsync<SetListWriteFinished>();
        Assert.Equal(SetListWriteResult.Failed, answer.Result);
        Assert.Contains("was saved as revision 2 but could not be read back", answer.Problem);
        Assert.Equal(new SetListsChanged(set.Id, 2, false), await rig.NextAsync<SetListsChanged>());
    }
}
