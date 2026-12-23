using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>Where the window of a join between these two songs may lie, and where a drag or a step puts it. Every window
/// it gives stays inside both songs.</summary>
public sealed class JoinWindowRules(SongProfile from, SongProfile to)
{
    private const int SuggestedBars = 16;

    private readonly SongProfile _from = from;
    private readonly SongProfile _to = to;
    private readonly int[] _lengths = [1, 2, 4, 8, 16, 32, 64];

    private int LongestBars => _lengths[^1];

    /// <summary>For a join nobody planned: leave where the outro starts, and enter so that the window ends where the
    /// intro does. An outro too short for it gets a shorter window. A song without an outro leaves on its last phrase
    /// line with room; one without an intro enters at bar 0.</summary>
    public JoinWindow Suggest()
    {
        var latest = Math.Max(0, _from.TotalBars - SuggestedBars);
        var leave = _from.Sections.LastOrDefault(section => section.Kind == DeckSectionKind.Outro)?.StartBar
            ?? PhraseLineNear(latest, 0, latest) ?? latest;
        var length = _lengths.LastOrDefault(bars => bars <= SuggestedBars && leave + bars <= _from.TotalBars && bars <= _to.TotalBars, SuggestedBars);
        var intro = _to.Sections.FirstOrDefault(section => section.Kind == DeckSectionKind.Intro);
        var enter = intro is null ? 0 : Math.Max(0, intro.StartBar + intro.Bars - length);
        return new JoinWindow(leave, enter, length);
    }

    /// <summary>The same window, moved and shortened as little as it takes to lie inside both songs.</summary>
    public JoinWindow Fit(JoinWindow window)
    {
        var length = Math.Clamp(window.LengthBars, 1, Math.Max(1, Math.Min(LongestBars, Math.Min(_from.TotalBars, _to.TotalBars))));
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

    /// <summary>The window with its end dragged to <paramref name="bar"/> of the outgoing song: only the length changes.</summary>
    public JoinWindow MoveEnd(JoinWindow window, double bar, bool free) =>
        window with { LengthBars = Place(bar, window.FromBar + 1, window.FromBar + RoomFor(window), free) - window.FromBar };

    /// <summary>The next longer of the usual lengths; null when there is none, or a song has no room for it.</summary>
    public JoinWindow? Longer(JoinWindow window)
    {
        var length = _lengths.FirstOrDefault(bars => bars > window.LengthBars);
        return length > 0 && length <= RoomFor(window) ? window with { LengthBars = length } : null;
    }

    /// <summary>The next shorter of the usual lengths; null when there is none.</summary>
    public JoinWindow? Shorter(JoinWindow window)
    {
        var length = _lengths.LastOrDefault(bars => bars < window.LengthBars);
        return length > 0 ? window with { LengthBars = length } : null;
    }

    private int RoomFor(JoinWindow window) =>
        Math.Min(LongestBars, Math.Min(_from.TotalBars - window.FromBar, _to.TotalBars - window.ToBar));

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
