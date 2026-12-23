using Sholto.Data.Library;

namespace Sholto.Interface.MainUI.SetLists;

public static class KeyRefExtensions
{
    /// <summary>The two keys mix: the same number on the Camelot wheel, or neighbours. The bus gives the App's own answer
    /// only for the deck that plays; a test holds this to the same rule.</summary>
    public static bool MixesWith(this KeyRef key, KeyRef other)
    {
        var apart = Math.Abs(key.CamelotNumber - other.CamelotNumber);
        return apart is 0 or 1 or 11;   // 12 and 1 are neighbours
    }
}
