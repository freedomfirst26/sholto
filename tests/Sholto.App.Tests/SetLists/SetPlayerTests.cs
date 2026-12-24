using Sholto.App.Transitions;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.SetLists;

/// <summary>A set while it plays: what is loaded where, when the join is armed, and how the set follows the DJ. Tracks are
/// 70 bars at 124 BPM; a planned join leaves at bar 40 and enters at bar 8 over 16 bars unless stated.</summary>
public class SetPlayerTests
{
    /// <summary>A started set of a, b, c: a plays on deck 1 from bar 0, b waits on deck 2.</summary>
    private static (SetPlaySim Sim, SetSong A, SetSong B, SetSong C) Playing(JoinState join = JoinState.Ready)
    {
        var sim = new SetPlaySim();
        var (a, b, c) = (sim.Song("a", state: join), sim.Song("b"), sim.Song("c"));
        sim.Save(a, b, c);
        sim.Press();
        sim.Play(0);
        sim.Frame();
        return (sim, a, b, c);
    }

    private static (SetPlaySim Sim, SetSong A, SetSong B, SetSong C) Armed()
    {
        var x = Playing();
        x.Sim.Seek(0, 30);
        x.Sim.Frame();
        return x;
    }

    /// <summary>The conductor opens the join on its bar: both decks play.</summary>
    private static void RunJoin(SetPlaySim sim, int incoming)
    {
        sim.Transitions.Stage = TransitionStage.PreRoll;
        sim.Play(incoming);
        sim.Frame();
        sim.Seek(1 - incoming, 40);
        sim.Transitions.Stage = TransitionStage.Running;
        sim.Frame();
    }

    // ---- START ---------------------------------------------------------------------------------------------

    [Fact]
    public void Start_with_nothing_playing_loads_the_first_two_songs_and_presses_no_play()
    {
        var sim = new SetPlaySim();
        var (a, b) = (sim.Song("a"), sim.Song("b"));
        sim.Save(a, b, sim.Song("c"));

        sim.Press();

        Assert.Equal([(0, sim.PathOf("a")), (1, sim.PathOf("b"))], sim.Loads.Select(l => (l.Deck, l.FilePath)));
        Assert.All(sim.Loads, l =>
        {
            Assert.False(l.ReplacePlaying);
            Assert.Equal(InterfaceIds.MainUI, l.Origin.InterfaceId);
            Assert.Equal("set-list", l.Origin.ControlId);
        });
        Assert.False(sim.Decks.A.IsPlaying);
        Assert.Equal(0, sim.Decks.PortsA.Spy.TogglePlayCalls + sim.Decks.PortsB.Spy.TogglePlayCalls);
        Assert.Equal((SetPlayStage.Planned, SetPlayReason.None, 40), (sim.Last.Stage, sim.Last.Reason, sim.Last.BarsToGo));
        Assert.Equal((a.EntryId, 0, b.EntryId, 1), (sim.Last.CurrentEntryId, sim.Last.CurrentDeck, sim.Last.NextEntryId, sim.Last.NextDeck));
    }

    [Fact]
    public void Start_from_a_later_song_begins_there()
    {
        var sim = new SetPlaySim();
        var b = sim.Song("b");
        sim.Save(sim.Song("a"), b, sim.Song("c"));

        sim.Press(b.EntryId);

        Assert.Equal(["/music/b.mp3", "/music/c.mp3"], sim.Loads.Select(l => l.FilePath));
        Assert.Equal(b.EntryId, sim.Last.CurrentEntryId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Start_picks_up_at_the_song_already_playing(bool named)
    {
        var sim = new SetPlaySim();
        var (b, c) = (sim.Song("b"), sim.Song("c"));
        sim.Save(sim.Song("a"), b, c);
        sim.LoadByHand(1, "b");
        sim.Play(1);
        sim.Frame();

        sim.Press(named ? b.EntryId : Guid.Empty);

        var load = Assert.Single(sim.Loads);
        Assert.Equal((0, sim.PathOf("c")), (load.Deck, load.FilePath));
        Assert.Equal((b.EntryId, 1, c.EntryId, 0), (sim.Last.CurrentEntryId, sim.Last.CurrentDeck, sim.Last.NextEntryId, sim.Last.NextDeck));
    }

    [Fact]
    public void Start_while_another_song_plays_loads_the_first_song_for_a_mix_by_hand()
    {
        var sim = new SetPlaySim();
        var (a, b) = (sim.Song("a"), sim.Song("b"));
        sim.Save(a, b);
        sim.Play(0);
        sim.Frame();

        sim.Press();

        Assert.Equal((1, sim.PathOf("a")), (sim.Loads.Single().Deck, sim.Loads.Single().FilePath));
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.Unplanned), (sim.Last.Stage, sim.Last.Reason));
        Assert.Equal((Guid.Empty, a.EntryId, 1), (sim.Last.CurrentEntryId, sim.Last.NextEntryId, sim.Last.NextDeck));

        // Mixed in by hand, the set carries on: the song it came out of is done with.
        sim.Play(1);
        sim.Frame();
        sim.Pause(0);
        sim.Frame();
        Assert.Equal((a.EntryId, 1), (sim.Last.CurrentEntryId, sim.Last.CurrentDeck));
        sim.Run(5.1);
        Assert.Equal((0, sim.PathOf("b")), (sim.Loads[^1].Deck, sim.Loads[^1].FilePath));
    }

    [Fact]
    public void Start_with_both_decks_playing_is_refused()
    {
        var sim = new SetPlaySim();
        sim.Save(sim.Song("a"), sim.Song("b"));
        sim.Play(0);
        sim.Play(1);
        sim.Frame();

        sim.Press();

        Assert.Equal((SetPlayStage.Off, SetPlayReason.DeckBusy), (sim.Last.Stage, sim.Last.Reason));
        Assert.Empty(sim.Loads);
    }

    [Fact]
    public void Start_of_a_set_that_is_not_there_is_refused()
    {
        var sim = new SetPlaySim();

        sim.Press();

        Assert.Equal((SetPlayStage.Off, SetPlayReason.SongMissing), (sim.Last.Stage, sim.Last.Reason));
        Assert.Empty(sim.Loads);
    }

    [Fact]
    public void Start_from_a_place_the_set_does_not_have_is_refused()
    {
        var sim = new SetPlaySim();
        sim.Save(sim.Song("a"));

        sim.Press(Guid.NewGuid());

        Assert.Equal((SetPlayStage.Off, SetPlayReason.SongMissing), (sim.Last.Stage, sim.Last.Reason));
    }

    [Fact]
    public void A_set_still_being_read_starts_on_the_frame_after_it_arrives_unless_stopped_first()
    {
        var sim = new SetPlaySim();
        sim.Save(sim.Song("a"), sim.Song("b"));
        var pending = sim.Reader.Pending = new();
        sim.Press();
        sim.Frame();
        Assert.Empty(sim.Loads);

        pending.SetResult(sim.Reader.Detail);
        sim.Frame();
        Assert.Equal(2, sim.Loads.Count);

        pending = sim.Reader.Pending = new();
        sim.Press();
        sim.Stop();
        pending.SetResult(sim.Reader.Detail);
        sim.Frame();
        Assert.Equal(SetPlayStage.Off, sim.Last.Stage);
        Assert.Equal(2, sim.Loads.Count);
    }

    // ---- The join ------------------------------------------------------------------------------------------

    [Fact]
    public void Arms_sixteen_bars_before_and_not_sooner()
    {
        var (sim, _, _, _) = Playing();
        sim.Seek(0, 23.9);
        sim.Frame();
        Assert.Empty(sim.Transitions.Armed);
        Assert.Equal((SetPlayStage.Planned, 17), (sim.Last.Stage, sim.Last.BarsToGo));

        sim.Run(0.4);

        Assert.Equal([(1, new PlannedJoin(40, 8, 16, JoinStyle.Blend))], sim.Transitions.Armed);
        Assert.Equal((SetPlayStage.Armed, 16), (sim.Last.Stage, sim.Last.BarsToGo));
    }

    [Fact]
    public void A_stopped_song_arms_only_once_it_plays()
    {
        var (sim, _, _, _) = Playing();
        sim.Pause(0);
        sim.Seek(0, 30);
        sim.Frame();
        Assert.Empty(sim.Transitions.Armed);

        sim.Play(0);
        sim.Frame();

        Assert.Single(sim.Transitions.Armed);
    }

    [Fact]
    public void Two_songs_through_a_planned_join_and_the_third_loads_five_seconds_after_the_first_stops()
    {
        var (sim, _, b, c) = Armed();
        RunJoin(sim, incoming: 1);
        Assert.Equal((SetPlayStage.Running, 16), (sim.Last.Stage, sim.Last.BarsToGo));

        sim.Transitions.Stage = TransitionStage.Done;
        sim.Seek(0, 56);
        sim.Frame();
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.None), (sim.Last.Stage, sim.Last.Reason));
        Assert.Empty(sim.Settle.Begun);

        sim.Pause(0);
        sim.Frame();
        Assert.Equal((b.EntryId, 1, c.EntryId, 0), (sim.Last.CurrentEntryId, sim.Last.CurrentDeck, sim.Last.NextEntryId, sim.Last.NextDeck));
        Assert.Equal([1], sim.Settle.Begun);
        Assert.True(sim.Settle.Active);

        sim.Run(4.9);
        Assert.Equal(2, sim.Loads.Count);
        Assert.Equal(SetPlayStage.Loading, sim.Last.Stage);
        sim.Run(0.1);
        Assert.Equal((0, sim.PathOf("c")), (sim.Loads[^1].Deck, sim.Loads[^1].FilePath));
        Assert.Equal(3, sim.Loads.Count);
        Assert.Equal(SetPlayStage.Planned, sim.Last.Stage);
        Assert.Single(sim.Transitions.Armed);
    }

    [Fact]
    public void Restarting_the_outgoing_deck_restarts_the_wait_and_nothing_loads_onto_it_while_it_plays()
    {
        var (sim, _, _, _) = Armed();
        RunJoin(sim, incoming: 1);
        sim.Pause(0);
        sim.Frame();
        sim.Run(3);
        sim.Play(0);
        sim.Run(6);
        Assert.Equal(2, sim.Loads.Count);
        Assert.Equal((SetPlayStage.Loading, SetPlayReason.DeckBusy), (sim.Last.Stage, sim.Last.Reason));

        sim.Pause(0);
        sim.Frame();
        sim.Run(4.9);
        Assert.Equal(2, sim.Loads.Count);
        sim.Run(0.2);
        Assert.Equal(3, sim.Loads.Count);
    }

    [Fact]
    public void The_djs_own_song_is_never_replaced()
    {
        var (sim, _, _, _) = Armed();
        RunJoin(sim, incoming: 1);
        sim.Pause(0);
        sim.Frame();
        sim.LoadByHand(0, "own");

        sim.Run(8);

        Assert.Equal(2, sim.Loads.Count);
        Assert.Equal((SetPlayStage.Loading, SetPlayReason.DeckBusy), (sim.Last.Stage, sim.Last.Reason));
    }

    [Fact]
    public void A_next_song_the_dj_replaced_is_not_put_back()
    {
        var (sim, _, _, _) = Playing();
        sim.LoadByHand(1, "a");

        sim.Run(1);

        Assert.Equal(2, sim.Loads.Count);
        Assert.Equal((SetPlayStage.Loading, SetPlayReason.DeckBusy), (sim.Last.Stage, sim.Last.Reason));
    }

    [Theory]
    [InlineData(JoinState.Unplanned, SetPlayReason.Unplanned)]
    [InlineData(JoinState.NeedsCheck, SetPlayReason.NeedsCheck)]
    [InlineData(JoinState.PastEnd, SetPlayReason.NeedsCheck)]
    [InlineData(JoinState.Overlaps, SetPlayReason.NeedsCheck)]
    [InlineData(JoinState.TempoTooFar, SetPlayReason.TempoTooFar)]
    [InlineData(JoinState.NeedsAnalysis, SetPlayReason.NeedsAnalysis)]
    [InlineData(JoinState.SongMissing, SetPlayReason.SongMissing)]
    public void A_join_that_is_not_ready_is_mixed_by_hand_and_the_set_still_advances(JoinState state, SetPlayReason why)
    {
        var (sim, _, b, _) = Playing(state);
        sim.Seek(0, 30);
        sim.Frame();
        Assert.Empty(sim.Transitions.Armed);
        Assert.Equal((SetPlayStage.ByHand, why), (sim.Last.Stage, sim.Last.Reason));

        sim.Play(1);
        sim.Frame();
        Assert.NotEqual(b.EntryId, sim.Last.CurrentEntryId);
        sim.Pause(0);
        sim.Frame();

        Assert.Equal(b.EntryId, sim.Last.CurrentEntryId);
        Assert.Equal([1], sim.Settle.Begun);
    }

    [Fact]
    public void A_take_over_is_not_armed_again_even_after_a_jump_back()
    {
        var (sim, _, _, _) = Armed();
        sim.Transitions.Stage = TransitionStage.Cancelled;
        sim.Frame();
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.TookOver), (sim.Last.Stage, sim.Last.Reason));

        sim.Seek(0, 5);
        sim.Frame();
        sim.Seek(0, 30);
        sim.Frame();

        Assert.Single(sim.Transitions.Armed);
        Assert.Equal(SetPlayReason.TookOver, sim.Last.Reason);
    }

    [Fact]
    public void A_join_whose_bar_has_passed_is_armed_after_a_jump_back()
    {
        var (sim, _, _, _) = Playing();
        sim.Seek(0, 41);
        sim.Frame();
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.JoinPassed), (sim.Last.Stage, sim.Last.Reason));
        sim.Seek(0, 30);
        sim.Frame();
        Assert.Empty(sim.Transitions.Armed);

        sim.Seek(0, 10);
        sim.Frame();
        Assert.Equal(SetPlayStage.Planned, sim.Last.Stage);
        sim.Seek(0, 30);
        sim.Frame();

        Assert.Single(sim.Transitions.Armed);
    }

    [Theory]
    [InlineData(TransitionRefusal.TempoOutOfReach, SetPlayReason.TempoTooFar)]
    [InlineData(TransitionRefusal.LinePassed, SetPlayReason.JoinPassed)]
    [InlineData(TransitionRefusal.AlreadyPlaying, SetPlayReason.Refused)]
    public void A_refusal_is_asked_once_and_again_after_a_jump_back(TransitionRefusal why, SetPlayReason shown)
    {
        var (sim, _, _, _) = Playing();
        sim.Transitions.OnArm = TransitionStage.Refused;
        sim.Transitions.Why = why;
        sim.Seek(0, 30);
        sim.Run(1);
        Assert.Single(sim.Transitions.Armed);
        Assert.Equal((SetPlayStage.ByHand, shown), (sim.Last.Stage, sim.Last.Reason));

        sim.Seek(0, 10);
        sim.Frame();
        sim.Seek(0, 30);
        sim.Frame();

        Assert.Equal(2, sim.Transitions.Armed.Count);
    }

    [Fact]
    public void Nothing_is_armed_while_a_transition_the_dj_queued_is_under_way()
    {
        var (sim, _, _, _) = Playing();
        sim.Transitions.Stage = TransitionStage.Armed;
        sim.Seek(0, 30);
        sim.Run(1);
        Assert.Empty(sim.Transitions.Armed);

        sim.Stop();

        Assert.Empty(sim.Transitions.Cancelled);
    }

    [Fact]
    public void A_transition_that_arms_ends_the_settle()
    {
        var (sim, _, _, _) = Playing(JoinState.Unplanned);
        sim.Play(1);
        sim.Frame();
        sim.Pause(0);
        sim.Frame();
        Assert.True(sim.Settle.Active);

        sim.Transitions.Stage = TransitionStage.Armed;
        sim.Frame();

        Assert.False(sim.Settle.Active);
    }

    // ---- Loading -------------------------------------------------------------------------------------------

    [Fact]
    public void Shows_loading_until_the_songs_land_and_by_hand_when_one_fails()
    {
        var sim = new SetPlaySim { HoldLoads = true };
        sim.Save(sim.Song("a"), sim.Song("b"));
        sim.Press();
        Assert.Equal((SetPlayStage.Loading, SetPlayReason.None), (sim.Last.Stage, sim.Last.Reason));

        sim.Land(0);
        sim.Frame();
        Assert.Equal(SetPlayStage.Loading, sim.Last.Stage);
        sim.Fail(1);
        sim.Run(1);

        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.LoadFailed), (sim.Last.Stage, sim.Last.Reason));
        Assert.Equal(2, sim.Loads.Count);
    }

    [Fact]
    public void A_missing_song_is_not_loaded()
    {
        var sim = new SetPlaySim();
        sim.Save(sim.Song("a", state: JoinState.SongMissing), sim.Song("b", profile: SongProfileState.FileMissing));

        sim.Press();

        Assert.Single(sim.Loads);
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.SongMissing), (sim.Last.Stage, sim.Last.Reason));
    }

    [Fact]
    public void The_same_song_twice_in_a_row_plays_across_both_decks()
    {
        var sim = new SetPlaySim();
        var (first, second, third) = (sim.Song("a"), sim.Song("a"), sim.Song("a"));
        sim.Save(first, second, third);
        sim.Press();
        sim.Play(0);
        sim.Frame();
        Assert.Equal(2, sim.Loads.Count);
        Assert.Equal((first.EntryId, second.EntryId), (sim.Last.CurrentEntryId, sim.Last.NextEntryId));

        sim.Play(1);
        sim.Frame();
        sim.Pause(0);
        sim.Frame();
        Assert.Equal((second.EntryId, 1, third.EntryId, 0),
            (sim.Last.CurrentEntryId, sim.Last.CurrentDeck, sim.Last.NextEntryId, sim.Last.NextDeck));

        // Deck 1 still holds the copy just played, so it is loaded afresh rather than taken as the third place.
        sim.Pause(1);
        sim.Play(0);
        sim.Frame();
        Assert.Equal(second.EntryId, sim.Last.CurrentEntryId);
        sim.Play(1);
        sim.Pause(0);
        sim.Frame();
        sim.Run(5.1);
        Assert.Equal(3, sim.Loads.Count);
        Assert.Equal((SetPlayStage.Planned, third.EntryId), (sim.Last.Stage, sim.Last.NextEntryId));
    }

    [Fact]
    public void A_song_that_comes_round_again_is_loaded_afresh_on_the_deck_it_was_mixed_out_of()
    {
        var sim = new SetPlaySim();
        var (first, second, again) = (sim.Song("a"), sim.Song("b"), sim.Song("a"));
        sim.Save(first, second, again);
        sim.Press();
        sim.Play(0);
        sim.Seek(0, 70);
        sim.Frame();
        sim.Play(1);
        sim.Pause(0);
        sim.Frame();

        sim.Run(5.1);

        Assert.Equal([sim.PathOf("a"), sim.PathOf("b"), sim.PathOf("a")], sim.Loads.Select(load => load.FilePath));
        Assert.Equal(0, sim.Decks.Bars.Bar(0), 2);   // the fresh copy, not the one left near its end
        Assert.Equal((SetPlayStage.Planned, second.EntryId, again.EntryId), (sim.Last.Stage, sim.Last.CurrentEntryId, sim.Last.NextEntryId));
    }

    [Fact]
    public void The_last_song_finishes_the_set()
    {
        var sim = new SetPlaySim();
        var b = sim.Song("b");
        sim.Save(sim.Song("a"), b);
        sim.Press();
        sim.Play(1);
        sim.Frame();

        Assert.Equal((SetPlayStage.Finished, b.EntryId, Guid.Empty), (sim.Last.Stage, sim.Last.CurrentEntryId, sim.Last.NextEntryId));
    }

    // ---- Edits ---------------------------------------------------------------------------------------------

    [Fact]
    public void A_changed_next_song_drops_the_armed_join_and_is_loaded_instead()
    {
        var (sim, a, b, c) = Armed();

        sim.Edit(a, c, b);
        sim.Frame();

        Assert.Equal([1], sim.Transitions.Cancelled);
        Assert.Equal((1, sim.PathOf("c")), (sim.Loads[^1].Deck, sim.Loads[^1].FilePath));
        Assert.Equal((a.EntryId, c.EntryId), (sim.Last.CurrentEntryId, sim.Last.NextEntryId));
        sim.Frame();
        Assert.Equal(2, sim.Transitions.Armed.Count);
        Assert.Equal(SetPlayStage.Armed, sim.Last.Stage);
    }

    [Fact]
    public void A_changed_join_is_armed_again_on_its_new_bars()
    {
        var (sim, a, b, c) = Armed();

        sim.Edit(a with { ToNext = a.ToNext! with { FromBar = 42 } }, b, c);
        sim.Frame();

        Assert.Equal([1], sim.Transitions.Cancelled);
        Assert.Equal(42, sim.Transitions.Armed[^1].Join.FromBar);
        Assert.Equal(2, sim.Loads.Count);
    }

    [Fact]
    public void An_edit_further_down_leaves_the_armed_join_alone()
    {
        var (sim, a, b, _) = Armed();

        sim.Edit(a with { ToNext = a.ToNext! with { Note = "new words" } }, b, sim.Song("d"));
        sim.Frame();

        Assert.Empty(sim.Transitions.Cancelled);
        Assert.Single(sim.Transitions.Armed);
        Assert.Equal(SetPlayStage.Armed, sim.Last.Stage);
    }

    [Fact]
    public void An_edit_while_the_join_runs_waits_for_the_mix_to_end()
    {
        var (sim, a, b, c) = Armed();
        RunJoin(sim, incoming: 1);

        sim.Edit(a, c, b, sim.Song("d"));
        sim.Frame();
        Assert.Equal((SetPlayStage.Running, b.EntryId), (sim.Last.Stage, sim.Last.NextEntryId));

        sim.Pause(0);
        sim.Frame();
        sim.Run(5.1);

        Assert.Equal(b.EntryId, sim.Last.CurrentEntryId);
        Assert.Equal(sim.PathOf("d"), sim.Loads[^1].FilePath);
    }

    [Fact]
    public void The_current_song_leaving_the_set_stops_it()
    {
        var (sim, _, b, c) = Armed();

        sim.Edit(b, c);

        Assert.Equal([1], sim.Transitions.Cancelled);
        Assert.Equal((SetPlayStage.Off, SetPlayReason.SetChanged), (sim.Last.Stage, sim.Last.Reason));
        Assert.True(sim.Decks.A.IsPlaying);
    }

    [Fact]
    public void Deleting_the_set_stops_it()
    {
        var (sim, _, _, _) = Playing();

        sim.Delete();

        Assert.Equal((SetPlayStage.Off, SetPlayReason.SetChanged), (sim.Last.Stage, sim.Last.Reason));
    }

    // ---- STOP and events -----------------------------------------------------------------------------------

    [Fact]
    public void Stop_drops_the_armed_join_and_touches_no_deck()
    {
        var (sim, _, _, _) = Armed();
        int seeks = sim.Decks.Seeks.Count;

        sim.Stop();
        sim.Run(10);

        Assert.Equal([1], sim.Transitions.Cancelled);
        Assert.False(sim.Settle.Active);
        Assert.Equal(2, sim.Loads.Count);
        Assert.Equal(seeks, sim.Decks.Seeks.Count);
        Assert.Equal(0, sim.Decks.PortsA.Spy.TogglePlayCalls + sim.Decks.PortsB.Spy.TogglePlayCalls);
        Assert.True(sim.Decks.A.IsPlaying);
        Assert.False(sim.Decks.B.IsPlaying);
        Assert.Equal((SetPlayStage.Off, SetPlayReason.None), (sim.Last.Stage, sim.Last.Reason));
    }

    [Fact]
    public void Publishes_only_changes()
    {
        var (sim, _, _, _) = Playing();
        int before = sim.Events.Count;

        // Less than a bar goes by.
        sim.Run(1);

        Assert.InRange(sim.Events.Count - before, 0, 1);
        for (int i = 1; i < sim.Events.Count; i++) Assert.NotEqual(sim.Events[i - 1], sim.Events[i]);
    }
}
