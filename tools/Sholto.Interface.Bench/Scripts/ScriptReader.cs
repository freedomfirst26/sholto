using System.Text.Json;

namespace Sholto.Interface.Bench.Scripts;

/// <inheritdoc cref="IScriptReader"/>
/// <remarks>Checks only what playing needs; the corpus itself is checked against its schema by the audio tests.</remarks>
public sealed class ScriptReader : IScriptReader
{
    public ScriptDocument Read(string path)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        var root = json.RootElement;
        int version = root.GetProperty("version").GetInt32();
        if (version != 1) throw new InvalidDataException($"script version {version} is not supported");

        var script = new ScriptDocument(
            root.GetProperty("name").GetString() ?? throw new InvalidDataException("the script has no name"),
            Path.GetDirectoryName(Path.GetFullPath(path)) ?? throw new InvalidDataException("the script has no folder"),
            root.GetProperty("decks").GetInt32(),
            root.GetProperty("channels").GetInt32(),
            root.GetProperty("block_frames").GetInt32(),
            root.GetProperty("sources").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.Clone()),
            [.. root.GetProperty("steps").EnumerateArray().Select(s => s.Clone())]);

        if (script.Decks < 1 || script.Channels < 1 || script.BlockFrames < 1)
            throw new InvalidDataException("decks, channels and block_frames must be at least 1");
        return script;
    }
}
