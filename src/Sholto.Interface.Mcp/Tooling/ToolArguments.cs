using System.Globalization;
using System.Text.Json;

namespace Sholto.Interface.Mcp.Tooling;

/// <summary>Typed reads of a call's JSON arguments. Every refusal is a <see cref="ToolArgumentException"/> naming the
/// field. Arguments that are not a JSON object count as empty. Decks and pads are 1-based in the JSON and 0-based here.</summary>
public sealed class ToolArguments(JsonElement json)
{
    private const int DeckCount = 2;
    private const int PadCount = 8;

    private readonly JsonElement _json = json;

    /// <summary>True when the field is there and not null.</summary>
    public bool Has(string name) => Find(name) is not null;

    /// <summary>The <c>deck</c> field: 1 or 2, returned as 0 or 1.</summary>
    public int Deck() => Deck("deck");

    /// <summary>A deck field by name: 1 or 2, returned as 0 or 1.</summary>
    public int Deck(string name) =>
        WholeIn(Required(name), 1, DeckCount) is { } deck
            ? deck - 1
            : throw new ToolArgumentException($"{name} must be 1 or 2");

    /// <summary>The <c>pad</c> field: 1 to 8, returned as 0 to 7.</summary>
    public int Pad() => Whole("pad", 1, PadCount) - 1;

    public int Whole(string name, int min, int max) => WholeFrom(Required(name), name, min, max);

    public int? WholeOrNull(string name, int min, int max) =>
        Find(name) is { } value ? WholeFrom(value, name, min, max) : null;

    /// <summary>A finite number between the two bounds, both included.</summary>
    public double Number(string name, double min, double max) => NumberFrom(Required(name), name, min, max);

    public double? NumberOrNull(string name, double min, double max) =>
        Find(name) is { } value ? NumberFrom(value, name, min, max) : null;

    /// <summary>Required text, trimmed; blank text counts as missing.</summary>
    public string Text(string name) => TextOrNull(name) ?? throw Missing(name);

    /// <summary>Optional text, trimmed; blank text counts as missing.</summary>
    public string? TextOrNull(string name)
    {
        if (Find(name) is not { } value) return null;
        if (value.ValueKind != JsonValueKind.String) throw new ToolArgumentException($"{name} must be text");
        var text = value.GetString()!.Trim();
        return text.Length == 0 ? null : text;
    }

    /// <summary>A true/false field; absent is false.</summary>
    public bool Flag(string name) => FlagOrNull(name) ?? false;

    public bool? FlagOrNull(string name) => Find(name)?.ValueKind switch
    {
        null => null,
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => throw new ToolArgumentException($"{name} must be true or false"),
    };

    /// <summary>One of <paramref name="allowed"/>, ignoring case; returns the entry as it is spelled there.</summary>
    public string Choice(string name, IReadOnlyList<string> allowed) => ChoiceOrNull(name, allowed) ?? throw Missing(name);

    public string? ChoiceOrNull(string name, IReadOnlyList<string> allowed)
    {
        if (Find(name) is not { } value) return null;
        var text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        return allowed.FirstOrDefault(entry => entry.Equals(text, StringComparison.OrdinalIgnoreCase))
            ?? throw new ToolArgumentException($"{name} must be one of: {string.Join(", ", allowed)}");
    }

    private JsonElement? Find(string name) =>
        _json.ValueKind == JsonValueKind.Object && _json.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null
            ? value
            : null;

    private JsonElement Required(string name) => Find(name) ?? throw Missing(name);

    private ToolArgumentException Missing(string name) => new($"{name} is required");

    private int WholeFrom(JsonElement value, string name, int min, int max) =>
        WholeIn(value, min, max)
        ?? throw new ToolArgumentException(string.Create(CultureInfo.InvariantCulture, $"{name} must be a whole number from {min} to {max}"));

    private double NumberFrom(JsonElement value, string name, double min, double max) =>
        NumberIn(value, min, max)
        ?? throw new ToolArgumentException(string.Create(CultureInfo.InvariantCulture, $"{name} must be a number from {min} to {max}"));

    // 2.0 is a whole number too: JSON has one number type.
    private int? WholeIn(JsonElement value, int min, int max) =>
        NumberIn(value, min, max) is { } number && double.IsInteger(number) ? (int)number : null;

    private double? NumberIn(JsonElement value, double min, double max) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) && double.IsFinite(number)
        && number >= min && number <= max
            ? number
            : null;
}
