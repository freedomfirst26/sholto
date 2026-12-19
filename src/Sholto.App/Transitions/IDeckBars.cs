namespace Sholto.App.Transitions;

/// <summary>A deck's position in bars from its first downbeat, on the grid its sections were computed on.
/// Read fresh on every call, so a seek or a grid nudge shows at once.</summary>
public interface IDeckBars
{
    /// <summary>The deck's playhead in bars: <c>(PlaybackSeconds - FirstDownbeatSec) / BarPeriodSec</c>;
    /// 0 when the deck has no grid.</summary>
    double Bar(int deck);

    /// <summary>The track time of <paramref name="bar"/>: <c>FirstDownbeatSec + bar * BarPeriodSec</c>.</summary>
    double Seconds(int deck, double bar);

    /// <summary>Beats in one of the deck's bars.</summary>
    int BeatsPerBar(int deck);
}
