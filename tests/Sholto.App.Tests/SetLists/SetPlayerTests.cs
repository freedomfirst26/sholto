using Sholto.App.Transitions;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.SetLists;

/// <summary>A set the DJ plays: what is loaded and when, which join a queue would find, and how the set follows the DJ. Tracks
/// are 70 bars at 124 BPM; a planned join leaves at bar 40 and enters at bar 8 over 16 bars unless stated.</summary>
public class SetPlayerTests
{
    /// <summary>A started set of a, b, c with the next song loaded: a plays on deck 1 from bar 0, b waits on deck 2.</summary>
    private static (SetPlaySim Sim, SetSong A, SetSong B, SetSong C) Playing(JoinState join = JoinState.Ready)
    {
        var sim = new SetPlaySim();
        var (a, b, c) = (sim.Song("a", state: join), sim.Song("b"), sim.Song("c"));
        sim.Save(a, b, c);
        sim.Press();
        sim.LoadNext();
        sim.Play(0);
        sim.Frame();
        return (sim, a, b, c);
    }

    /// <summary>The DJ queued deck 2 and the line is reached: both decks play.</summary>
    private static void RunJoin(SetPlaySim sim, int incoming = 1)
    {
        sim.Transition(TransitionStage.Armed, incoming, barsToGo: 2);
        sim.Frame();
        sim.Transition(TransitionStage.PreRoll, incoming, barsToGo: 1);
        sim.Play(incoming);
        sim.Frame();
        sim.Seek(1 - incoming, 40);
        sim.Transition(TransitionStage.Running, incoming, barsToGo: 16);
        sim.Frame();
    }

    private static (SetPlayStage, SetPlayReason) State(SetPlaySim sim) => (sim.Last.Stage, sim.Last.Reason);

    // ---- START ---------------------------------------------------------------------------------------------

    [Fact]
    public void Start_with_nothing_playing_loads_the_first_song_alone_and_presses_no_play()
    {
        var sim = new SetPlaySim();
        var (a, b) = (sim.Song("a"), sim.Song("b"));
        sim.Save(a, b, sim.Song("c"));

        sim.Press();
        sim.Run(10);

        var load = Assert.Single(sim.Loads);
        Assert.Equal((0, sim.PathOf("a"), false), (load.Deck, load.FilePath, load.ReplacePlaying));
        Assert.Equal((InterfaceIds.MainUI, "set-list"), (load.Origin.InterfaceId, load.Origin.ControlId));
        Assert.Equal(0, sim.Decks.PortsA.Spy.TogglePlayCalls + sim.Decks.PortsB.Spy.TogglePlayCalls);
        Assert.Equal((SetPlayStage.LoadNext, SetPlayReason.None, 40), (sim.Last.Stage, sim.Last.Reason, sim.Last.BarsToGo));
        Assert.Equal((a.EntryId, 0, b.EntryId, 1), (sim.Last.CurrentEntryId, sim.Last.CurrentDeck, sim.Last.NextEntryId, sim.Last.NextDeck));
    }

    [Fact]
    public void Start_from_a_later_song_begins_there()
    {
        var sim = new SetPlaySim();
        var b = sim.Song("b");
        sim.Save(sim.Song("a"), b, sim.Song("c"));

        sim.Press(b.EntryId);

        Assert.Equal(["/music/b.mp3"], sim.Loads.Select(l => l.FilePath));
        Assert.Equal(b.EntryId, sim.Last.CurrentEntryId);
    }

    [Fact]
    public void Start_leaves_a_song_that_already_waits_on_a_deck_where_it_is()
    {
        var sim = new SetPlaySim();
        sim.Save(sim.Song("a"), sim.Song("b"));
        sim.LoadByHand(1, "a");

        sim.Press();

        Assert.Empty(sim.Loads);
        Assert.Equal((1, 0), (sim.Last.CurrentDeck, sim.Last.NextDeck));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Start_picks_up_at_the_song_already_playing_and_loads_nothing(bool named)
    {
        var sim = new SetPlaySim();
        var (b, c) = (sim.Song("b"), sim.Song("c"));
        sim.Save(sim.Song("a"), b, c);
        sim.LoadByHand(1, "b");
        sim.Play(1);
        sim.Frame();

        sim.Press(named ? b.EntryId : Guid.Empty);

        Assert.Empty(sim.Loads);
        Assert.Equal((b.EntryId, 1, c.EntryId, 0), (sim.Last.CurrentEntryId, sim.Last.CurrentDeck, sim.Last.NextEntryId, sim.Last.NextDeck));
    }

    [Fact]
    public void Start_while_another_song_plays_waits_for_the_first_song_and_has_no_plan_for_it()
    {
        var sim = new SetPlaySim();
        var (a, b) = (sim.Song("a"), sim.Song("b"));
        sim.Save(a, b);
        sim.Play(0);
        sim.Frame();

        sim.Press();
        Assert.Empty(sim.Loads);
        sim.LoadNext();
        sim.Frame();

        Assert.Equal((1, sim.PathOf("a")), (sim.Loads.Single().Deck, sim.Loads.Single().FilePath));
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.Unplanned), State(sim));
        Assert.Null(sim.OfferedInto(1));
        Assert.Equal((Guid.Empty, a.EntryId, 1), (sim.Last.CurrentEntryId, sim.Last.NextEntryId, sim.Last.NextDeck));

        // Mixed in by hand, the set carries on.
        sim.Play(1);
        sim.Frame();
        sim.Pause(0);
        sim.Frame();
        Assert.Equal((a.EntryId, 1, b.EntryId, 0), (sim.Last.CurrentEntryId, sim.Last.CurrentDeck, sim.Last.NextEntryId, sim.Last.NextDeck));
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

        Assert.Equal((SetPlayStage.Off, SetPlayReason.DeckBusy), State(sim));
        Assert.Empty(sim.Loads);
    }

    [Fact]
    public void Start_of_a_set_or_a_place_that_is_not_there_is_refused()
    {
        var sim = new SetPlaySim();
        sim.Press();
        Assert.Equal((SetPlayStage.Off, SetPlayReason.SongMissing), State(sim));

        sim.Save(sim.Song("a"));
        sim.Press(Guid.NewGuid());
        Assert.Equal((SetPlayStage.Off, SetPlayReason.SongMissing), State(sim));
        Assert.Empty(sim.Loads);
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
        Assert.Single(sim.Loads);

        pending = sim.Reader.Pending = new();
        sim.Press();
        sim.Stop();
        pending.SetResult(sim.Reader.Detail);
        sim.Frame();
        Assert.Equal(SetPlayStage.Off, sim.Last.Stage);
        Assert.Single(sim.Loads);
    }

    // ---- LOAD NEXT -----------------------------------------------------------------------------------------

    [Fact]
    public void The_next_song_loads_when_the_DJ_asks_and_only_once()
    {
        var sim = new SetPlaySim();
        sim.Save(sim.Song("a"), sim.Song("b"));
        sim.Press();
        sim.Play(0);
        sim.Run(20);
        Assert.Single(sim.Loads);

        sim.LoadNext();
        sim.LoadNext();
        sim.Frame();

        Assert.Equal((1, sim.PathOf("b"), false), (sim.Loads[^1].Deck, sim.Loads[^1].FilePath, sim.Loads[^1].ReplacePlaying));
        Assert.Equal(2, sim.Loads.Count);
        Assert.False(sim.Decks.B.IsPlaying);
        Assert.Equal(SetPlayStage.Planned, sim.Last.Stage);
    }

    [Fact]
    public void A_playing_deck_is_never_loaded_and_the_deck_the_first_song_left_is_loaded_only_when_asked()
    {
        var (sim, _, b, c) = Playing();
        RunJoin(sim);
        sim.Transition(TransitionStage.Done);
        sim.Frame();
        sim.LoadNext();
        Assert.Equal(2, sim.Loads.Count);

        sim.Pause(0);
        sim.Run(20);
        Assert.Equal((b.EntryId, 1, c.EntryId, 0), (sim.Last.CurrentEntryId, sim.Last.CurrentDeck, sim.Last.NextEntryId, sim.Last.NextDeck));
        Assert.Equal((SetPlayStage.LoadNext, SetPlayReason.None), State(sim));
        Assert.Equal(2, sim.Loads.Count);

        // The DJ goes back to the first song for a while: its deck is not free.
        sim.Play(0);
        sim.Frame();
        sim.LoadNext();
        Assert.Equal((SetPlayStage.LoadNext, SetPlayReason.DeckBusy), State(sim));
        Assert.Equal(2, sim.Loads.Count);

        sim.Pause(0);
        sim.Frame();
        sim.LoadNext();
        Assert.Equal((0, sim.PathOf("c")), (sim.Loads[^1].Deck, sim.Loads[^1].FilePath));
    }

    [Fact]
    public void A_next_song_the_DJ_loads_by_hand_counts_just_the_same()
    {
        var sim = new SetPlaySim();
        sim.Save(sim.Song("a"), sim.Song("b"));
        sim.Press();

        sim.LoadByHand(1, "b");
        sim.Frame();

        Assert.Single(sim.Loads);
        Assert.Equal(SetPlayStage.Planned, sim.Last.Stage);
        Assert.NotNull(sim.OfferedInto(1));
    }

    [Fact]
    public void A_next_song_the_DJ_replaced_is_not_put_back_until_asked()
    {
        var (sim, _, _, _) = Playing();
        sim.LoadByHand(1, "own");

        sim.Run(1);
        Assert.Equal(2, sim.Loads.Count);
        Assert.Equal((SetPlayStage.LoadNext, SetPlayReason.None), State(sim));
        Assert.Null(sim.OfferedInto(1));

        sim.LoadNext();
        Assert.Equal(3, sim.Loads.Count);
    }

    [Fact]
    public void Shows_loading_until_the_song_lands_and_can_be_asked_again_when_it_fails()
    {
        var sim = new SetPlaySim();
        sim.Save(sim.Song("a"), sim.Song("b"));
        sim.Press();
        sim.HoldLoads = true;

        sim.LoadNext();
        sim.Frame();
        Assert.Equal((SetPlayStage.Loading, SetPlayReason.None), State(sim));
        sim.Fail(1);
        sim.Run(1);
        Assert.Equal((SetPlayStage.LoadNext, SetPlayReason.LoadFailed), State(sim));
        Assert.Equal(2, sim.Loads.Count);

        sim.HoldLoads = false;
        sim.LoadNext();
        sim.Frame();
        Assert.Equal(SetPlayStage.Planned, sim.Last.Stage);
    }

    [Fact]
    public void A_missing_song_is_not_loaded()
    {
        var sim = new SetPlaySim();
        sim.Save(sim.Song("a", state: JoinState.SongMissing), sim.Song("b", profile: SongProfileState.FileMissing));
        sim.Press();

        sim.LoadNext();

        Assert.Single(sim.Loads);
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.SongMissing), State(sim));
    }

    [Fact]
    public void A_song_that_comes_round_again_is_loaded_afresh_on_the_deck_it_was_mixed_out_of()
    {
        var sim = new SetPlaySim();
        var (first, second, again) = (sim.Song("a"), sim.Song("b"), sim.Song("a"));
        sim.Save(first, second, again);
        sim.Press();
        sim.LoadNext();
        sim.Play(0);
        sim.Seek(0, 60);
        sim.Frame();
        sim.Play(1);
        sim.Frame();
        sim.Pause(0);
        sim.Frame();
        Assert.Equal((SetPlayStage.LoadNext, again.EntryId), (sim.Last.Stage, sim.Last.NextEntryId));   // the copy just played does not count

        sim.LoadNext();
        sim.Frame();

        Assert.Equal([sim.PathOf("a"), sim.PathOf("b"), sim.PathOf("a")], sim.Loads.Select(load => load.FilePath));
        Assert.Equal(0, sim.Decks.Bars.Bar(0), 2);   // the fresh copy, not the one left near its end
        Assert.Equal((SetPlayStage.Planned, second.EntryId, again.EntryId), (sim.Last.Stage, sim.Last.CurrentEntryId, sim.Last.NextEntryId));
    }

    [Fact]
    public void The_same_song_twice_in_a_row_plays_across_both_decks()
    {
        var sim = new SetPlaySim();
        var (first, second) = (sim.Song("a"), sim.Song("a"));
        sim.Save(first, second);
        sim.Press();
        sim.LoadNext();
        sim.Play(0);
        sim.Frame();
        Assert.Equal((2, first.EntryId, second.EntryId), (sim.Loads.Count, sim.Last.CurrentEntryId, sim.Last.NextEntryId));

        sim.Play(1);
        sim.Frame();
        sim.Pause(0);
        sim.Frame();

        Assert.Equal((SetPlayStage.Finished, second.EntryId, 1), (sim.Last.Stage, sim.Last.CurrentEntryId, sim.Last.CurrentDeck));
    }

    // ---- The join ------------------------------------------------------------------------------------------

    [Fact]
    public void The_planned_join_is_offered_with_its_bars_length_and_stems_and_nothing_starts()
    {
        var (sim, _, _, _) = Playing();
        sim.Seek(0, 23.9);
        sim.Frame();

        Assert.Equal(new PlannedJoin(1, 40, 8, sim.Settings), sim.OfferedInto(1));
        Assert.Null(sim.OfferedInto(0));
        Assert.Equal((SetPlayStage.Planned, 17), (sim.Last.Stage, sim.Last.BarsToGo));

        // Left alone, the song plays past its join and the next one never starts.
        sim.Run(40);
        Assert.False(sim.Decks.B.IsPlaying);
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.JoinPassed), State(sim));
        Assert.NotNull(sim.OfferedInto(1));   // a late queue still enters on the planned bar
    }

    [Fact]
    public void Nothing_is_offered_before_the_next_song_is_on_its_deck()
    {
        var sim = new SetPlaySim();
        sim.Save(sim.Song("a"), sim.Song("b"));
        sim.Press();
        sim.Play(0);
        sim.Frame();

        Assert.Null(sim.OfferedInto(1));
    }

    [Fact]
    public void Once_the_DJ_queues_the_stage_and_the_bars_are_the_conductors()
    {
        var (sim, _, _, _) = Playing();

        sim.Transition(TransitionStage.Armed, barsToGo: 7);
        sim.Frame();
        Assert.Equal((SetPlayStage.Armed, 7), (sim.Last.Stage, sim.Last.BarsToGo));
        sim.Transition(TransitionStage.Cancelled);
        sim.Frame();
        Assert.Equal(SetPlayStage.Planned, sim.Last.Stage);

        RunJoin(sim);
        Assert.Equal((SetPlayStage.Running, 16), (sim.Last.Stage, sim.Last.BarsToGo));
        sim.Transition(TransitionStage.Done);
        sim.Frame();
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.None), State(sim));
    }

    [Fact]
    public void Taking_over_the_mix_leaves_it_to_the_DJ_and_the_set_still_advances()
    {
        var (sim, _, b, _) = Playing();
        RunJoin(sim);

        sim.Transition(TransitionStage.Cancelled);
        sim.Frame();
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.TookOver), State(sim));
        sim.Pause(0);
        sim.Frame();

        Assert.Equal((b.EntryId, 1), (sim.Last.CurrentEntryId, sim.Last.CurrentDeck));
    }

    [Theory]
    [InlineData(JoinState.Unplanned, SetPlayReason.Unplanned)]
    [InlineData(JoinState.NeedsCheck, SetPlayReason.NeedsCheck)]
    [InlineData(JoinState.PastEnd, SetPlayReason.NeedsCheck)]
    [InlineData(JoinState.Overlaps, SetPlayReason.NeedsCheck)]
    [InlineData(JoinState.TempoTooFar, SetPlayReason.TempoTooFar)]
    [InlineData(JoinState.NeedsAnalysis, SetPlayReason.NeedsAnalysis)]
    [InlineData(JoinState.SongMissing, SetPlayReason.SongMissing)]
    public void A_join_that_is_not_ready_is_not_offered_and_the_set_still_advances(JoinState state, SetPlayReason why)
    {
        var (sim, _, b, _) = Playing(state);
        Assert.Null(sim.OfferedInto(1));
        Assert.Equal((SetPlayStage.ByHand, why), State(sim));

        sim.Play(1);
        sim.Frame();
        Assert.NotEqual(b.EntryId, sim.Last.CurrentEntryId);
        sim.Pause(0);
        sim.Frame();

        Assert.Equal(b.EntryId, sim.Last.CurrentEntryId);
    }

    // ---- The tempo afterwards ------------------------------------------------------------------------------

    [Theory]
    [InlineData(true, true, true)]     // Sholto matched it for the transition
    [InlineData(true, false, false)]   // the DJ chose another tempo since
    [InlineData(false, true, false)]   // the DJ mixed by hand: BEAT SYNC's tempo is the DJ's
    public void Only_a_tempo_Sholto_matched_for_the_transition_settles_back(bool queued, bool matched, bool settles)
    {
        var (sim, _, _, _) = Playing();
        sim.Decks.B.MatchEffectiveBpm(123);
        if (queued) RunJoin(sim);
        else sim.Play(1);
        if (!matched) sim.Decks.B.SetEffectiveBpm(125);
        sim.Frame();
        Assert.Empty(sim.Settle.Begun);

        sim.Pause(0);
        if (queued) sim.Transition(TransitionStage.Done);   // the conductor sees the stop first
        sim.Frame();

        Assert.Equal(settles ? [1] : [], sim.Settle.Begun);
    }

    [Fact]
    public void A_transition_that_is_queued_ends_the_settle()
    {
        var (sim, _, _, _) = Playing();
        sim.Decks.B.MatchEffectiveBpm(123);
        RunJoin(sim);
        sim.Transition(TransitionStage.Done);
        sim.Pause(0);
        sim.Frame();
        Assert.True(sim.Settle.Active);

        sim.Transition(TransitionStage.Armed, toDeck: 0);
        sim.Frame();

        Assert.False(sim.Settle.Active);
    }

    // ---- Edits and STOP ------------------------------------------------------------------------------------

    [Fact]
    public void The_last_song_finishes_the_set()
    {
        var sim = new SetPlaySim();
        var b = sim.Song("b");
        sim.Save(sim.Song("a"), b);
        sim.Press();
        sim.LoadNext();
        sim.Frame();
        sim.Play(1);
        sim.Frame();

        Assert.Equal((SetPlayStage.Finished, b.EntryId, Guid.Empty), (sim.Last.Stage, sim.Last.CurrentEntryId, sim.Last.NextEntryId));
    }

    [Fact]
    public void An_edit_changes_what_the_next_queue_finds_and_loads_nothing()
    {
        var (sim, a, b, c) = Playing();

        sim.Edit(a with { ToNext = a.ToNext! with { FromBar = 42 } }, b, c);
        sim.Frame();
        Assert.Equal(42, sim.OfferedInto(1)!.Value.FromBar);

        sim.Edit(a, c, b);
        sim.Frame();
        Assert.Null(sim.OfferedInto(1));   // deck 2 holds b, and c is next now
        Assert.Equal((SetPlayStage.LoadNext, c.EntryId), (sim.Last.Stage, sim.Last.NextEntryId));
        Assert.Equal(2, sim.Loads.Count);
    }

    [Fact]
    public void An_edit_while_the_mix_runs_waits_for_it_to_end()
    {
        var (sim, a, b, c) = Playing();
        RunJoin(sim);
        var d = sim.Song("d");

        sim.Edit(a, c, b, d);
        sim.Frame();
        Assert.Equal((SetPlayStage.Running, b.EntryId), (sim.Last.Stage, sim.Last.NextEntryId));

        sim.Transition(TransitionStage.Done);
        sim.Pause(0);
        sim.Run(1);

        Assert.Equal((b.EntryId, d.EntryId), (sim.Last.CurrentEntryId, sim.Last.NextEntryId));
    }

    [Fact]
    public void The_current_song_leaving_the_set_or_the_set_being_deleted_stops_it()
    {
        var (sim, _, b, c) = Playing();
        sim.Edit(b, c);
        Assert.Equal((SetPlayStage.Off, SetPlayReason.SetChanged), State(sim));
        Assert.Null(sim.OfferedInto(1));
        Assert.True(sim.Decks.A.IsPlaying);

        (sim, _, _, _) = Playing();
        sim.Delete();
        Assert.Equal((SetPlayStage.Off, SetPlayReason.SetChanged), State(sim));
    }

    [Fact]
    public void Stop_touches_no_deck_and_offers_nothing_more()
    {
        var (sim, _, _, _) = Playing();
        int seeks = sim.Decks.Seeks.Count;

        sim.Stop();
        sim.Run(10);

        Assert.Null(sim.OfferedInto(1));
        Assert.Equal((2, seeks), (sim.Loads.Count, sim.Decks.Seeks.Count));
        Assert.Equal(0, sim.Decks.PortsA.Spy.TogglePlayCalls + sim.Decks.PortsB.Spy.TogglePlayCalls);
        Assert.True(sim.Decks.A.IsPlaying);
        Assert.False(sim.Decks.B.IsPlaying);
        Assert.Equal((SetPlayStage.Off, SetPlayReason.None), State(sim));

        sim.LoadNext();
        Assert.Equal(2, sim.Loads.Count);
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
