using Sholto.App.Transitions;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="IJoinLengths"/>
public sealed class JoinLengths(IAutoLength auto) : IJoinLengths
{
    private readonly IAutoLength _auto = auto;

    public int Bars(TransitionLength length, SongProfile from, int fromBar, SongProfile to, int toBar)
    {
        if (length != TransitionLength.Auto) return (int)length;
        int? incoming = BarsToChange(to, toBar);
        bool together = incoming is { } opening && from.Sections.Any(section => section.StartBar + section.Bars == fromBar + opening);
        return _auto.Bars(BarsToChange(from, fromBar), incoming, together, Math.Min(from.TotalBars - fromBar, to.TotalBars - toBar));
    }

    /// <summary>Bars to the end of the section <paramref name="bar"/> is in; null when it is in none.</summary>
    private int? BarsToChange(SongProfile song, int bar) =>
        song.Sections.FirstOrDefault(section => section.StartBar <= bar && bar < section.StartBar + section.Bars) is { } section
            ? section.StartBar + section.Bars - bar
            : null;
}
