using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>Where the window of a join between these two songs may lie, and where a drag or a step puts it. Every window
/// it gives stays inside both songs.</summary>
public sealed class JoinWindowRules(SongProfile from, SongProfile to)
{
    private const int SuggestedBars = 16;

    private readonly SongProfile _from = from;
    private readonly SongProfile _to = to;

    // The fixed lengths of a phrase transition, shortest first, and the same after Auto: what a step goes through.
    private readonly int[] _lengths = [4, 8, 16, 32];
    private readonly TransitionLength[] _steps =
        [TransitionLength.Auto, TransitionLength.Four, TransitionLength.Eight, TransitionLength.Sixteen, TransitionLength.ThirtyTwo];

    /// <summary>For a join nobody planned: leave where the outro starts, and enter so that the window ends where the
    /// intro does. An outro too short for it gets a shorter window. A song without an outro leaves on its last phrase
    /// line with room; one without an intro enters at bar 0.</summary>
    public JoinWindow Suggest()
    {
        var latest = Math.Max(0, _from.TotalBars - SuggestedBars);
        var leave = _from.Sections.LastOrDefault(section => section.Kind == DeckSectionKind.Outro)?.StartBar
            ?? PhraseLineNear(latest, 0, latest) ?? latest;
        var length = _lengths.LastOrDefault(bars => bars <= SuggestedBars && leave + bars <= _from.TotalBars && bars <= _to.TotalBars, _lengths[0]);
        var intro = _to.Sections.FirstOrDefault(section => section.Kind == DeckSectionKind.Intro);
        var enter = intro is null ? 0 : Math.Max(0, intro.StartBar + intro.Bars - length);
        return new JoinWindow(leave, enter, length);
    }

    /// <summary>The same window, moved and shortened as little as it takes to lie inside both songs, on one of the lengths.</summary>
    public JoinWindow Fit(JoinWindow window)
    {
        var length = LongestWithin(Math.Min(window.LengthBars, Math.Min(_from.TotalBars, _to.TotalBars)));
        return new JoinWindow(
            Math.Clamp(window.FromBar, 0, Math.Max(0, _from.TotalBars - length)),
            Math.Clamp(window.ToBar, 0, Math.Max(0, _to.TotalBars - length)),
            length);
    }

    /// <summary>The window with its start dragged to <paramref name="bar"/> of the outgoing song: both songs move by the
    /// same bars, so they stay lined up. It snaps to the outgoing song's phrase lines unless <paramref name="free"/>.</summary>
    public JoinWindow MoveStart(JoinWindow window, double bar, bool free)
    {
        var earliest = window.FromBar - Math.Min(window.FromBar, window.ToBar);
        var latest = window.FromBar + Math.Min(_from.TotalBars - window.FromBar, _to.TotalBars - window.ToBar) - window.LengthBars;
        var start = Place(bar, earliest, latest, free);
        return window with { FromBar = start, ToBar = window.ToBar + start - window.FromBar };
    }

    /// <summary>The window with its end dragged to <paramref name="bar"/> of the outgoing song: only the length changes, to the
    /// nearest of 4, 8, 16 and 32 bars that both songs have room for.</summary>
    public JoinWindow MoveEnd(JoinWindow window, double bar)
    {
        var room = RoomFor(window);
        return window with
        {
            LengthBars = _lengths.Where(bars => bars <= room).DefaultIfEmpty(_lengths[0]).MinBy(bars => Math.Abs(window.FromBar + bars - bar)),
        };
    }

    /// <summary>The next longer length, from Auto up; null when there is none, or a song has no room for it.</summary>
    public TransitionLength? Longer(TransitionLength length, JoinWindow window) =>
        Array.IndexOf(_steps, length) is var at && at + 1 < _steps.Length && (int)_steps[at + 1] <= RoomFor(window) ? _steps[at + 1] : null;

    /// <summary>The next shorter length, down to Auto; null when there is none.</summary>
    public TransitionLength? Shorter(TransitionLength length) => Array.IndexOf(_steps, length) is var at && at > 0 ? _steps[at - 1] : null;

    private int LongestWithin(int bars) => _lengths.LastOrDefault(length => length <= bars, _lengths[0]);

    private int RoomFor(JoinWindow window) => Math.Min(_from.TotalBars - window.FromBar, _to.TotalBars - window.ToBar);

    /// <summary>The bar nearest <paramref name="bar"/> from <paramref name="first"/> to <paramref name="last"/>; on a phrase
    /// line unless free or none lies there.</summary>
    private int Place(double bar, int first, int last, bool free) =>
        (free ? null : PhraseLineNear(bar, first, last))
        ?? (int)Math.Clamp(Math.Round(bar, MidpointRounding.AwayFromZero), first, Math.Max(first, last));

    private int? PhraseLineNear(double bar, int first, int last)
    {
        DeckPhraseGrid grid = _from.PhraseGrid;
        if (grid.PhraseBars <= 0) return null;
        var line = grid.PhaseBar + (int)Math.Round((bar - grid.PhaseBar) / grid.PhraseBars, MidpointRounding.AwayFromZero) * grid.PhraseBars;
        while (line < first) line += grid.PhraseBars;
        while (line > last) line -= grid.PhraseBars;
        return line >= first ? line : null;
    }
}
