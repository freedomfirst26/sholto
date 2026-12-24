using Sholto.App.Performance;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Xunit;

namespace Sholto.App.Tests.SetLists;

/// <summary>One set followed from START to its last song with the real transition: the DJ loads, starts, queues and stops; Sholto
/// starts the queued song on its planned bar.</summary>
public class PlayedSetTests
{
    private const double FrameMs = 16;

    // The magnet holds two locked decks together with tiny speed changes.
    private const double MagnetTrimBpm = 0.15;

    [Fact]
    public void The_next_song_is_on_its_enter_bar_when_the_playing_one_reaches_its_leave_bar()
    {
        var songs = new HarbourFriday();
        var stored = songs.Set([songs.PressureSystems, songs.LowTide], songs.Join(0, songs.PressureSystems, songs.LowTide, 152, 16));
        var sim = new PlayedSetSim(songs.Read(stored, songs.PressureSystems, songs.LowTide));
        var decks = sim.Decks;

        sim.Start();
        Assert.Equal("Pressure Systems", decks.A.LoadedTrack!.Title);
        Assert.False(decks.A.IsPlaying);   // a set never starts sound by itself
        Assert.Equal(SetPlayStage.LoadNext, sim.Last.Stage);
        sim.LoadNext();
        Assert.Equal("Low Tide", decks.B.LoadedTrack!.Title);

        decks.PortsA.Spy.Play();
        sim.Frame(FrameMs);
        Assert.Equal(SetPlayStage.Planned, sim.Last.Stage);
        decks.Queue();
        while (decks.Bars.Bar(0) < 152) sim.Frame(FrameMs);

        Assert.True(decks.B.IsPlaying);
        Assert.InRange(Math.Abs(decks.B.PlaybackSeconds - decks.Bars.Seconds(1, 16)), 0, FrameMs / 1000 * 1.01);
        Assert.InRange(decks.B.EffectiveBpm, 124 - MagnetTrimBpm, 124 + MagnetTrimBpm);
        Assert.Equal(SetPlayStage.Running, sim.Last.Stage);
        Assert.Equal(16, sim.Last.BarsToGo);

        // The window ends 16 bars later, still in time, and both decks play on until the DJ stops the first.
        while (decks.Bars.Bar(0) < 168.5) sim.Frame(FrameMs);
        Assert.Equal(decks.Bars.Bar(0) - 152, decks.Bars.Bar(1) - 16, 1);
        Assert.True(decks.A.IsPlaying);
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.None), (sim.Last.Stage, sim.Last.Reason));

        decks.PortsA.Spy.Pause();
        double tempoAtHandOver = decks.B.EffectiveBpm;
        double bar = decks.Bars.Bar(1);
        while (decks.Bars.Bar(1) < bar + 18) sim.Frame(FrameMs);

        Assert.InRange(tempoAtHandOver, 124 - MagnetTrimBpm, 124 + MagnetTrimBpm);
        Assert.Equal(124.5, decks.B.EffectiveBpm, 2);   // settled back to its own tempo
        Assert.Equal((SetPlayStage.Finished, stored.Entries[1].Id, 1), (sim.Last.Stage, sim.Last.CurrentEntryId, sim.Last.CurrentDeck));
        Assert.Equal(
            [SetPlayStage.Off, SetPlayStage.LoadNext, SetPlayStage.Planned, SetPlayStage.Armed, SetPlayStage.Running, SetPlayStage.ByHand, SetPlayStage.Finished],
            Stages(sim.Events));
    }

    [Fact]
    public void A_song_nobody_queues_never_starts()
    {
        var songs = new HarbourFriday();
        var stored = songs.Set([songs.PressureSystems, songs.LowTide], songs.Join(0, songs.PressureSystems, songs.LowTide, 24, 16));
        var sim = new PlayedSetSim(songs.Read(stored, songs.PressureSystems, songs.LowTide));
        sim.Start();
        sim.LoadNext();
        sim.Decks.PortsA.Spy.Play();

        while (sim.Decks.Bars.Bar(0) < 45) sim.Frame(FrameMs);

        Assert.False(sim.Decks.B.IsPlaying);
        Assert.Equal(TransitionStage.Idle, sim.Decks.Conductor.Stage);
        Assert.Equal((SetPlayStage.ByHand, SetPlayReason.JoinPassed), (sim.Last.Stage, sim.Last.Reason));

        // Late, the queue still works: the next phrase line, on the planned entry.
        sim.Decks.Queue();
        Assert.Equal((48, 16), (sim.Decks.Last.FromBar, sim.Decks.Last.ToBar));
    }

    [Fact]
    public void A_tempo_the_DJ_chose_during_the_mix_stays()
    {
        var songs = new HarbourFriday();
        var stored = songs.Set([songs.PressureSystems, songs.LowTide], songs.Join(0, songs.PressureSystems, songs.LowTide, 8, 16));
        var sim = new PlayedSetSim(songs.Read(stored, songs.PressureSystems, songs.LowTide));
        var decks = sim.Decks;
        sim.Start();
        sim.LoadNext();
        decks.PortsA.Spy.Play();
        sim.Frame(FrameMs);
        decks.Queue();
        while (decks.Bars.Bar(0) < 12) sim.Frame(FrameMs);

        new SetTempoBpmHandler(decks.Decks, decks.Magnet).Handle(new SetTempoBpm(1, 123, new Origin(InterfaceIds.Bench, "test", "tempo")));
        sim.Frame(FrameMs);
        decks.PortsA.Spy.Pause();
        double bar = decks.Bars.Bar(1);
        while (decks.Bars.Bar(1) < bar + 18) sim.Frame(FrameMs);

        Assert.Equal(SetPlayStage.Finished, sim.Last.Stage);
        Assert.Equal(123, decks.B.EffectiveBpm, 2);
    }

    /// <summary>The stages in the order they came, each run of the same one counted once.</summary>
    private List<SetPlayStage> Stages(IReadOnlyList<SetPlayChanged> events)
    {
        var stages = new List<SetPlayStage>();
        foreach (var e in events)
            if (stages.Count == 0 || stages[^1] != e.Stage) stages.Add(e.Stage);
        return stages;
    }
}
