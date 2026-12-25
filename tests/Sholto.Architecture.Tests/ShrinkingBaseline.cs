namespace Sholto.Architecture.Tests;

/// <summary>Today's known breaks of one rule, frozen. A break that is not listed fails, and so does an entry that is no
/// longer a break, so the list can only shrink. An entry covers its whole file or type: a second break of the same kind in there
/// goes unnoticed. The rule and the fix are written into the failure: for most rules that
/// message is the only place they are written down.</summary>
public sealed class ShrinkingBaseline(string rule, string fix, params string[] entries)
{
    private readonly string _rule = rule;
    private readonly string _fix = fix;
    private readonly string[] _entries = entries;

    /// <summary>What is wrong with <paramref name="found"/>, ready to show, or null when it matches the list.
    /// <c>Key</c> names a break the way the list does; <c>Where</c> says where to look.</summary>
    public string? Problem(IReadOnlyCollection<(string Key, string Where)> found)
    {
        var added = found.Where(hit => !_entries.Contains(hit.Key, StringComparer.Ordinal))
            .Select(hit => $"  {hit.Key}  ({hit.Where})").Distinct().ToList();
        if (added.Count > 0)
            return $"{_rule}\nFix: {_fix}\nDo not add these to the baseline:\n{string.Join("\n", added)}";

        var gone = _entries.Except(found.Select(hit => hit.Key), StringComparer.Ordinal).ToList();
        return gone.Count == 0
            ? null
            : $"{_rule}\nThese no longer break the rule. Delete them from the baseline in this test:\n  {string.Join("\n  ", gone)}";
    }
}
