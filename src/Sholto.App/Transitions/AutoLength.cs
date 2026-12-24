using Microsoft.Extensions.Options;

namespace Sholto.App.Transitions;

/// <summary>See <see cref="IAutoLength"/>. Counted from the IN marker, in this order:
/// <list type="number">
/// <item>The incoming track's opening section ends after 4, 8, 16 or 32 bars and the outgoing track changes section on that
/// same bar: that length.</item>
/// <item>Otherwise the longest length that ends before, or with, whichever section ends first, so neither track changes in
/// the middle of the mix. With the sections of only one track known, that track decides.</item>
/// <item>No sections known on either: <see cref="TransitionOptions.FallbackLengthBars"/>, one phrase. The line is a phrase
/// line on both tracks, so one phrase later is one too.</item>
/// </list>
/// The result always ends before either track does, unless not even the shortest length fits; then it is the shortest.</summary>
public sealed class AutoLength(IOptions<TransitionOptions> options) : IAutoLength
{
    // What the DJ can pick by hand (TransitionLength), shortest first.
    private readonly int[] _lengths = [4, 8, 16, 32];

    private readonly int _fallbackBars = options.Value.FallbackLengthBars;

    public int Bars(int? outgoing, int? incoming, bool changeTogether, int room)
    {
        if (outgoing is not null && incoming is { } opening && opening <= room
            && Array.IndexOf(_lengths, opening) >= 0 && changeTogether)
            return opening;

        int limit = (outgoing, incoming) switch
        {
            ({ } a, { } b) => Math.Min(a, b),
            ({ } a, null) => a,
            (null, { } b) => b,
            _ => _fallbackBars,
        };
        return Longest(Math.Min(limit, room));
    }

    private int Longest(int bars)
    {
        int best = _lengths[0];
        foreach (int length in _lengths)
            if (length <= bars) best = length;
        return best;
    }
}
