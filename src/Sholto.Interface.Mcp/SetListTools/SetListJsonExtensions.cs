using System.Text.Json;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary>How the song and set list replies spell values the other replies do not have.</summary>
internal static class SetListJsonExtensions
{
    /// <summary>An enum value in snake case: <c>NeedsAnalysis</c> becomes <c>needs_analysis</c>.</summary>
    public static void WriteSnake<T>(this Utf8JsonWriter json, string name, T value) where T : struct, Enum =>
        json.WriteString(name, JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString()));

    /// <summary>An id, or null for the empty one.</summary>
    public static void WriteId(this Utf8JsonWriter json, string name, Guid id)
    {
        if (id == Guid.Empty) json.WriteNull(name);
        else json.WriteString(name, id);
    }

    /// <summary>A number to <paramref name="decimals"/> decimals, or null when there is none.</summary>
    public static void WriteRoundedTo(this Utf8JsonWriter json, string name, double? value, int decimals)
    {
        if (value is { } number && double.IsFinite(number)) json.WriteNumber(name, Math.Round(number, decimals));
        else json.WriteNull(name);
    }
}
