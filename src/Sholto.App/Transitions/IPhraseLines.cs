namespace Sholto.App.Transitions;

/// <summary>Where a deck's phrase lines fall, in whole bars from its first downbeat.</summary>
public interface IPhraseLines
{
    /// <summary>The first line <c>b &gt;= fromBar + minLeadBars</c> inside the track (<c>b</c> below its bar
    /// count); null when there is none or the deck has no grid.</summary>
    int? NextLine(int deck, double fromBar, double minLeadBars);

    /// <summary>The last line <c>b &lt;= bar</c> with <c>b &gt;= 0</c>; null when there is none or the deck has
    /// no grid.</summary>
    int? LineAtOrBefore(int deck, double bar);
}
