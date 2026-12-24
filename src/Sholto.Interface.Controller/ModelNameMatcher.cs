namespace Sholto.Interface.Controller;

/// <summary>Finds a controller's model name in the text a system gives for a device. Only a whole name counts: one model's
/// name can be the start of another's (DDJ-1000 and DDJ-1000SRT), and the two need different mappings.</summary>
public sealed class ModelNameMatcher
{
    /// <summary>True if <paramref name="deviceText"/> holds <paramref name="modelName"/> with no letter or digit directly
    /// before or after it. Upper and lower case are the same.</summary>
    public bool Matches(string deviceText, string modelName)
    {
        if (modelName.Length == 0) return false;
        for (int at = 0; (at = deviceText.IndexOf(modelName, at, StringComparison.OrdinalIgnoreCase)) >= 0; at++)
        {
            int end = at + modelName.Length;
            if ((at == 0 || !char.IsLetterOrDigit(deviceText[at - 1])) && (end == deviceText.Length || !char.IsLetterOrDigit(deviceText[end])))
                return true;
        }
        return false;
    }
}
