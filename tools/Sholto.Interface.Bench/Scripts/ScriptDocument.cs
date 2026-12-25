using System.Text.Json;

namespace Sholto.Interface.Bench.Scripts;

/// <summary>One scenario script as read from its file. Sources and steps stay as JSON: each is read where it is used.</summary>
public sealed record ScriptDocument(
    string Name,
    int Decks,
    int Channels,
    int BlockFrames,
    IReadOnlyDictionary<string, JsonElement> Sources,
    IReadOnlyList<JsonElement> Steps);
