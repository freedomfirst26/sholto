using Sholto.App.Decks;
using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.Harness.State;

/// <summary>Where the phrase transition stands at the end of a harness run, with each deck's fractional bar on
/// the grid the conductor plans on (<c>SectionGrid</c>: bars from the first downbeat). Decks are 0-based, as on the
/// bus. <see cref="IncomingErrorMs"/> is the incoming deck's distance from where it should be, given where the
/// outgoing deck is: <c>(Bar(to) - (ToBar + Bar(from) - FromBar)) x BarPeriodSec(to)</c>, in milliseconds.</summary>
public sealed class TransitionStateSnapshot
{
    private const int DeckCount = 2;
    private const double MsPerSecond = 1000.0;

    public string Stage { get; init; } = nameof(TransitionStage.Idle);
    public int FromDeck { get; init; } = -1;
    public int ToDeck { get; init; } = -1;
    public int FromBar { get; init; }
    public int ToBar { get; init; }
    public int BarsToGo { get; init; }
    public int BeatsToGo { get; init; }
    public string Why { get; init; } = nameof(TransitionRefusal.None);

    /// <summary>Every stage the transition went through, in order (Idle, Armed, PreRoll, Running, Done for a
    /// queued start with its silent pre-roll; no PreRoll for a late start).</summary>
    public IReadOnlyList<string> Stages { get; init; } = [];

    /// <summary>Each deck's playhead in bars from its first downbeat (index 0 and 1); 0 without a grid.</summary>
    public IReadOnlyList<double> Bar { get; init; } = [];

    /// <summary>Each deck's bar length in seconds (index 0 and 1); 0 without a grid.</summary>
    public IReadOnlyList<double> BarPeriodSec { get; init; } = [];

    /// <summary>The incoming deck's bar error in milliseconds; null while no transition has both decks.</summary>
    public double? IncomingErrorMs { get; init; }

    /// <summary>Whether each deck is playing (index 0 and 1).</summary>
    public IReadOnlyList<bool> Playing { get; init; } = [];

    /// <summary>From the IN marker to the OUT marker, in bars; 0 while none is under way.</summary>
    public int LengthBars { get; init; }

    /// <summary>The settings' length: Auto, or a number of bars by name.</summary>
    public string? Length { get; init; }

    /// <summary>How the picked stems move: Switch or Ride.</summary>
    public string? StemMove { get; init; }

    /// <summary>Whether the editor may still change them: false while mixing.</summary>
    public bool Editable { get; init; }

    public TransitionStateSnapshot() { }

    /// <summary>Snapshots <paramref name="latest"/> (null: nothing published yet) and the <paramref name="stages"/>
    /// it passed through, with its <paramref name="settings"/>, over the two decks of <paramref name="decks"/>.</summary>
    public TransitionStateSnapshot(TransitionChanged? latest, IEnumerable<TransitionStage> stages, TransitionSettingsChanged? settings, IDecks decks)
    {
        Length = settings?.Current.Length.ToString();
        StemMove = settings?.Current.StemMove.ToString();
        Editable = settings?.Editable ?? false;
        Playing = [.. Enumerable.Range(0, DeckCount).Select(i => decks.DeckFor(i).Loading.IsPlaying)];
        Stages = [.. stages.Select(s => s.ToString())];
        var bar = new double[DeckCount];
        var period = new double[DeckCount];
        for (int i = 0; i < DeckCount; i++)
        {
            var session = decks.DeckFor(i);
            var grid = session.SectionGrid;
            period[i] = grid.BarPeriodSec;
            bar[i] = period[i] > 0 ? (session.PlaybackSeconds - grid.FirstDownbeatSec) / period[i] : 0.0;
        }
        Bar = bar;
        BarPeriodSec = period;
        if (latest is not { } t) return;
        Stage = t.Stage.ToString();
        FromDeck = t.FromDeck;
        ToDeck = t.ToDeck;
        FromBar = t.FromBar;
        ToBar = t.ToBar;
        LengthBars = t.LengthBars;
        BarsToGo = t.BarsToGo;
        BeatsToGo = t.BeatsToGo;
        Why = t.Why.ToString();
        if (t.FromDeck is 0 or 1 && t.ToDeck is 0 or 1)
            IncomingErrorMs = (bar[t.ToDeck] - (t.ToBar + bar[t.FromDeck] - t.FromBar)) * period[t.ToDeck] * MsPerSecond;
    }
}
