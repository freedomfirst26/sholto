using Sholto.Data.SetLists;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls.PhraseTransitions;
using Sholto.Interface.MainUI.PhraseTransitions;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>What the list and the decks show of a playing set, for everything the set player can say.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class SetPlayViewModelTests
{
    private readonly SetPlayRig _rig = new();
    private readonly DeckBarClock _clock = new(0.5, 2.0);

    private SetJoinViewModel Join => _rig.Rows[1].Join!;

    [Fact]
    public void Nothing_plays_nothing_is_marked()
    {
        _rig.Vm.Mark(_rig.Set.Id, _rig.Rows);

        Assert.False(_rig.Vm.IsPlaying);
        Assert.All(_rig.Rows, row => Assert.Equal(SetSongPart.None, row.Play.Part));
        Assert.All(_rig.Rows.Where(row => row.HasJoin), row => Assert.Null(row.Join!.Play));
    }

    [Theory]
    [InlineData(SetPlayStage.Loading, SetJoinIcon.Blend, "")]
    [InlineData(SetPlayStage.Planned, SetJoinIcon.Blend, "9")]
    [InlineData(SetPlayStage.Armed, SetJoinIcon.Armed, "9")]
    [InlineData(SetPlayStage.Running, SetJoinIcon.Running, "9")]
    [InlineData(SetPlayStage.ByHand, SetJoinIcon.Done, "")]
    public void Each_stage_shows_on_the_live_join(SetPlayStage stage, SetJoinIcon icon, string countdown)
    {
        _rig.Say(stage, bars: 9);

        Assert.Equal(icon, Join.Icon);
        Assert.Equal(countdown, Join.CountdownText);
        Assert.Equal(countdown != "", Join.ShowCountdown);
        Assert.NotEqual(Join.ShowCountdown, Join.ShowNode);
        Assert.Equal([SetSongPart.Played, SetSongPart.Current, SetSongPart.Next, SetSongPart.None], _rig.Rows.Select(row => row.Play.Part));
        Assert.Equal(SetJoinIcon.Done, _rig.Rows[0].Join!.Icon);
        Assert.False(_rig.Rows[0].Join!.ShowLength);
        Assert.Null(_rig.Rows[2].Join!.Play);
        Assert.Equal(stage == SetPlayStage.Loading, _rig.Rows[2].IsWaiting);
        Assert.True(_rig.Rows[2].IsOnDeck2);
        Assert.False(_rig.Rows[1].IsOnDeck2);
    }

    [Fact]
    public void Finished_leaves_the_last_song_current_and_every_join_done()
    {
        _rig.Say(SetPlayStage.Finished, current: 3);

        Assert.True(_rig.Rows[3].IsCurrent);
        Assert.All(_rig.Rows[..3], row => Assert.True(row.IsPlayed && row.Join!.Icon == SetJoinIcon.Done));
    }

    [Fact]
    public void Off_clears_every_mark()
    {
        _rig.Say(SetPlayStage.Armed, bars: 6);
        _rig.SayOff();

        Assert.False(_rig.Vm.IsPlaying);
        Assert.All(_rig.Rows, row => Assert.False(row.IsPlayed || row.IsOnDeck));
        Assert.Equal(SetJoinIcon.Blend, Join.Icon);
        Assert.True(Join.ShowLength);
        Assert.Empty(_rig.Notices);
    }

    [Theory]
    [InlineData(SetPlayReason.Unplanned, SetJoinIcon.Unplanned)]
    [InlineData(SetPlayReason.TookOver, SetJoinIcon.Running)]
    [InlineData(SetPlayReason.JoinPassed, SetJoinIcon.Check)]
    [InlineData(SetPlayReason.TempoTooFar, SetJoinIcon.Tempo)]
    [InlineData(SetPlayReason.NeedsAnalysis, SetJoinIcon.Analyse)]
    [InlineData(SetPlayReason.NeedsCheck, SetJoinIcon.Check)]
    [InlineData(SetPlayReason.SongMissing, SetJoinIcon.Missing)]
    [InlineData(SetPlayReason.LoadFailed, SetJoinIcon.Missing)]
    [InlineData(SetPlayReason.Refused, SetJoinIcon.Check)]
    public void By_hand_shows_the_picture_of_its_reason(SetPlayReason why, SetJoinIcon icon)
    {
        _rig.Say(SetPlayStage.ByHand, why);

        Assert.Equal(icon, Join.Icon);
        Assert.False(Join.HasCountdown);
        Assert.Contains("by hand", Join.Tip);
    }

    [Fact]
    public void The_countdown_follows_the_player()
    {
        var told = new List<string?>();
        _rig.Say(SetPlayStage.Armed, bars: 6);
        Join.PropertyChanged += (_, e) => told.Add(e.PropertyName);

        _rig.Say(SetPlayStage.Armed, bars: 5);

        Assert.Equal("5", Join.CountdownText);
        Assert.Contains(nameof(SetJoinViewModel.CountdownText), told);
    }

    [Fact]
    public void A_song_from_outside_the_set_leaves_only_the_next_one_marked()
    {
        _rig.Bus.Publish(new SetPlayChanged(_rig.Set.Id, SetPlayStage.ByHand, SetPlayReason.Unplanned, Guid.Empty, 0, _rig.Rows[2].EntryId, 1, 0));

        Assert.Equal([SetSongPart.Played, SetSongPart.Played, SetSongPart.Next, SetSongPart.None], _rig.Rows.Select(row => row.Play.Part));
        Assert.Null(Join.Play);
    }

    [Fact]
    public void Another_open_set_is_not_marked()
    {
        _rig.Say(SetPlayStage.Armed, bars: 6);

        _rig.Vm.Mark(Guid.NewGuid(), _rig.Rows);

        Assert.All(_rig.Rows, row => Assert.Equal(SetSongPart.None, row.Play.Part));
    }

    [Fact]
    public void The_playhead_is_on_the_current_song_while_its_deck_holds_it()
    {
        _rig.Holds(0, _rig.Rows[1].Song.FilePath);
        _rig.Say(SetPlayStage.Planned, bars: 40);
        _rig.Frame(0, 0.25);
        _rig.Frame(1, 0.75);
        Assert.Equal(0.25, _rig.Rows[1].PlayPosition);
        Assert.Null(_rig.Rows[2].PlayPosition);

        _rig.Holds(0, "/music/other.mp3");
        _rig.Say(SetPlayStage.ByHand, SetPlayReason.TookOver);
        _rig.Frame(0, 0.5);
        Assert.Null(_rig.Rows[1].PlayPosition);
    }

    [Fact]
    public void Toggle_starts_the_open_set_and_then_stops()
    {
        _rig.Vm.Toggle(_rig.Set.Id);
        _rig.Say(SetPlayStage.Planned, bars: 40);
        _rig.Vm.Toggle(_rig.Set.Id);

        Assert.Equal((_rig.Set.Id, Guid.Empty), _rig.Sent[0] is StartSetList start ? (start.SetListId, start.FromEntryId) : default);
        Assert.IsType<StopSetList>(_rig.Sent[1]);
    }

    [Theory]
    [InlineData(SetPlayReason.DeckBusy, "both decks are playing")]
    [InlineData(SetPlayReason.SongMissing, "no song to start with")]
    [InlineData(SetPlayReason.LoadFailed, "could not be read")]
    [InlineData(SetPlayReason.SetChanged, "The set stopped")]
    public void A_set_that_did_not_start_or_stopped_says_why(SetPlayReason why, string words)
    {
        _rig.SayOff(why);

        Assert.Contains(words, Assert.Single(_rig.Notices));
    }

    [Fact]
    public void Both_decks_show_the_join_as_soon_as_it_is_planned()
    {
        var windows = new TransitionWindowFactory(_rig.Vm);
        var asked = 0;
        windows.Changed += () => asked++;
        var idle = Transition(TransitionStage.Idle);

        _rig.Say(SetPlayStage.Loading);
        Assert.Null(windows.Create(idle, 0, _clock));

        _rig.Say(SetPlayStage.Planned, bars: 40);
        var outgoing = windows.Create(idle, 0, _clock)!;
        var incoming = windows.Create(idle, 1, _clock)!;
        Assert.Equal((304.5, 336.5, true, false), (outgoing.LineSec, outgoing.EndSec, outgoing.IsOutgoing, outgoing.ShowCountdown));
        Assert.Equal((32.5, 64.5, false, false), (incoming.LineSec, incoming.EndSec, incoming.IsOutgoing, incoming.ShowCountdown));
        Assert.Null(windows.Create(idle, 1, new DeckBarClock(0.5, 0)));

        // Counting down changes nothing on the decks.
        var before = asked;
        _rig.Say(SetPlayStage.Planned, bars: 39);
        Assert.Equal(before, asked);

        // A transition under way is what the decks show.
        Assert.True(windows.Create(Transition(TransitionStage.Armed), 0, _clock)!.ShowCountdown);
        _rig.Say(SetPlayStage.ByHand, SetPlayReason.TookOver);
        Assert.Null(windows.Create(idle, 0, _clock));
    }

    [Fact]
    public void An_edit_of_the_playing_set_moves_the_window()
    {
        var windows = new TransitionWindowFactory(_rig.Vm);
        _rig.Say(SetPlayStage.Planned, bars: 40);

        _rig.Sets.Put(_rig.Planned(_rig.Set, 100, 8) with { Revision = 2 });

        Assert.Equal(200.5, windows.Create(Transition(TransitionStage.Idle), 0, _clock)!.LineSec);
    }

    [Fact]
    public void With_no_set_playing_the_decks_show_the_join_of_the_set_on_screen()
    {
        var onDecks = new SetJoinOnDecks(_rig.Bus);
        onDecks.Show(_rig.Planned(_rig.Set, 100, 8));
        var windows = new TransitionWindowFactory(_rig.Vm, onDecks);
        var asked = 0;
        windows.Changed += () => asked++;
        var idle = Transition(TransitionStage.Idle);

        _rig.Holds(0, "/music/song2.mp3");
        _rig.Holds(1, "/music/song3.mp3");
        Assert.Equal(1, asked);
        Assert.Equal((200.5, 232.5, true, false), Shape(windows.Create(idle, 0, _clock)!));
        Assert.Equal((16.5, 48.5, false, false), Shape(windows.Create(idle, 1, _clock)!));

        // The playing set takes over, even before it has a join to show, and gives back when it stops.
        _rig.Say(SetPlayStage.Loading);
        Assert.Null(windows.Create(idle, 0, _clock));
        Assert.Equal(2, asked);
        _rig.SayOff();
        Assert.NotNull(windows.Create(idle, 0, _clock));
        Assert.Equal(3, asked);
    }

    [Theory]
    [InlineData(TransitionStage.Armed, JoinStyle.Blend, true, false)]
    [InlineData(TransitionStage.PreRoll, JoinStyle.Cut, false, true)]
    [InlineData(TransitionStage.Running, JoinStyle.Blend, false, false)]
    public void The_chip_between_the_decks_says_blend_or_cut_while_it_counts_down(TransitionStage stage, JoinStyle style, bool blend, bool cut)
    {
        _rig.Sets.PutSilently(_rig.Set with { Songs = [.. _rig.Set.Songs.Select(place => place with { ToNext = place.ToNext is { } join ? join with { Style = style } : null })] });
        var chip = new TransitionChipViewModelFactory(_rig.Bus, setPlay: _rig.Vm).Create();
        _rig.Bus.Publish(Transition(stage));
        Assert.False(chip.IsBlend || chip.IsCut);   // queued by hand: no set, no style

        var told = new List<string?>();
        chip.PropertyChanged += (_, e) => told.Add(e.PropertyName);
        _rig.Say(stage == TransitionStage.Running ? SetPlayStage.Running : SetPlayStage.Armed, bars: 6);

        Assert.Equal((blend, cut), (chip.IsBlend, chip.IsCut));
        Assert.Contains(nameof(chip.IsBlend), told);
        Assert.Contains(nameof(chip.IsCut), told);
    }

    /// <summary>The DJ may queue the next song on a phrase line of their own while the set still counts down to its join.</summary>
    [Fact]
    public void A_transition_queued_by_hand_while_a_set_plays_shows_no_style()
    {
        var chip = new TransitionChipViewModelFactory(_rig.Bus, setPlay: _rig.Vm).Create();
        _rig.Say(SetPlayStage.Planned, bars: 40);

        _rig.Bus.Publish(Transition(TransitionStage.Armed));

        Assert.False(chip.IsBlend || chip.IsCut);
    }

    private (double Line, double End, bool Outgoing, bool Countdown) Shape(WaveformTransitionWindow window) =>
        (window.LineSec, window.EndSec, window.IsOutgoing, window.ShowCountdown);

    private TransitionChanged Transition(TransitionStage stage) => new(stage, 0, 1, 152, 16, 16, 6, 0, false, TransitionRefusal.None);
}
