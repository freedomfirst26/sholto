using System.Text.Json;

namespace Sholto.Interface.Bench.Scripts;

/// <summary>One scenario script as read from its file. Sources and steps stay as JSON: each is read where it is used.
/// <c>Folder</c> is the one the file is in, for the files its sources name.</summary>
public sealed record ScriptDocument(
    string Name,
    string Folder,
    int Decks,
    int Channels,
    int BlockFrames,
    IReadOnlyDictionary<string, JsonElement> Sources,
    IReadOnlyList<JsonElement> Steps);
