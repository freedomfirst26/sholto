using Sholto.App.Memory;
using Sholto.Data.Decks;

namespace Sholto.App.Tests.Memory;

public class PlayingDecksGcLatencyTests
{
    private readonly RecordingGcLatencyPolicy _policy = new();
    private readonly PlayingDecksGcLatency _governor;

    public PlayingDecksGcLatencyTests() => _governor = new PlayingDecksGcLatency(_policy);

    private void Phase(int deck, PlayPhase phase) => _governor.Handle(new DeckPlayStateChanged(deck, phase, false));

    [Fact]
    public void The_first_deck_to_play_enters_low_latency_once()
    {
        Phase(0, PlayPhase.Playing);
        Phase(1, PlayPhase.Playing);
        Phase(0, PlayPhase.Ending);

        Assert.Equal(1, _policy.Entered);
        Assert.Equal(0, _policy.Left);
    }

    [Fact]
    public void It_leaves_only_when_the_last_playing_deck_stops()
    {
        Phase(0, PlayPhase.Playing);
        Phase(1, PlayPhase.Playing);
        Phase(0, PlayPhase.Stopped);
        Assert.Equal(0, _policy.Left);

        Phase(1, PlayPhase.Stopped);
        Assert.Equal(1, _policy.Left);
        Assert.False(_governor.AnyPlaying);
    }

    [Fact]
    public void Stopped_decks_never_enter()
    {
        Phase(0, PlayPhase.Stopped);
        Phase(1, PlayPhase.Stopped);

        Assert.Equal(0, _policy.Entered);
        Assert.Equal(0, _policy.Left);
    }

    [Fact]
    public void The_ending_flash_counts_as_playing()
    {
        Phase(1, PlayPhase.Ending);
        Assert.True(_governor.AnyPlaying);
        Assert.Equal(1, _policy.Entered);
    }
}
