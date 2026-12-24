namespace Sholto.Interface.Controller;

/// <summary>Finds a controller's model name in the text a system gives for a device. Only a whole name counts: one model's
/// name can be the start of another's (DDJ-1000 and DDJ-1000SRT, or Party Mix and Party Mix MKII), and the two need
/// different mappings.</summary>
public sealed class ModelNameMatcher
{
    /// <summary>Words that, straight after a model's name, make it the name of another model. A later version of a unit can
    /// send other messages, so it is not taken for the first. Any word that starts with <see cref="VersionMark"/> is one
    /// too (MK2, MKII).</summary>
    private readonly string[] _otherModelWords = ["II", "III", "Live", "Pro"];
    private const string VersionMark = "MK";

    /// <summary>True if <paramref name="deviceText"/> holds <paramref name="modelName"/> with no letter or digit directly
    /// before or after it, and no word after it that makes it another model. Upper and lower case are the same.</summary>
    public bool Matches(string deviceText, string modelName)
    {
        if (modelName.Length == 0) return false;
        for (int at = 0; (at = deviceText.IndexOf(modelName, at, StringComparison.OrdinalIgnoreCase)) >= 0; at++)
        {
            int end = at + modelName.Length;
            if ((at == 0 || !char.IsLetterOrDigit(deviceText[at - 1]))
                && (end == deviceText.Length || !char.IsLetterOrDigit(deviceText[end]))
                && !NamesOtherModel(deviceText.AsSpan(end)))
                return true;
        }
        return false;
    }

    /// <summary>Whether the first word of <paramref name="rest"/>, one space, dash or underscore on, is such a word.</summary>
    private bool NamesOtherModel(ReadOnlySpan<char> rest)
    {
        if (rest.Length == 0 || rest[0] is not (' ' or '-' or '_')) return false;
        rest = rest[1..];
        int length = 0;
        while (length < rest.Length && char.IsLetterOrDigit(rest[length])) length++;
        var word = rest[..length];
        if (word.StartsWith(VersionMark, StringComparison.OrdinalIgnoreCase)) return true;
        foreach (var other in _otherModelWords)
            if (word.Equals(other, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }
}
