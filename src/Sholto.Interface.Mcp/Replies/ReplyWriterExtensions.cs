using System.Text.Json;

namespace Sholto.Interface.Mcp.Replies;

/// <summary>How values are spelled in every reply: numbers to three decimals, enums in lower case, decks from one.</summary>
internal static class ReplyWriterExtensions
{
    private const int Decimals = 3;

    /// <summary>A number, or null when there is none (JSON cannot carry NaN or infinity, so those are null too).</summary>
    public static void WriteRounded(this Utf8JsonWriter json, string name, double? value)
    {
        if (value is { } number && double.IsFinite(number)) json.WriteNumber(name, Math.Round(number, Decimals));
        else json.WriteNull(name);
    }

    public static void WriteLower<T>(this Utf8JsonWriter json, string name, T value) where T : struct, Enum =>
        json.WriteString(name, value.ToString().ToLowerInvariant());

    /// <summary>Deck 0 or 1 as 1 or 2; anything else is null.</summary>
    public static void WriteDeckNumber(this Utf8JsonWriter json, string name, int deck)
    {
        if (deck is 0 or 1) json.WriteNumber(name, deck + 1);
        else json.WriteNull(name);
    }
}
