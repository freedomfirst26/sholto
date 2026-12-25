using System.Text.Json;

namespace Sholto.App.Audio.Tests.Characterisation;

/// <summary>The rules of a scenario script that a schema cannot say: names that must exist, orders that need an earlier
/// one, and the comparison level. Run only on a script that already passes the schema.</summary>
internal sealed class ScriptRules
{
    private const int MaxRenderFrames = 48000 * 10;

    /// <summary>Every effect's own parameter ids; each also has 100, its Mix.</summary>
    private readonly Dictionary<string, int[]> _params = new()
    {
        ["trim"] = [1, 2], ["eq3"] = [0, 1, 2], ["echo"] = [0, 1], ["roll"] = [0, 1], ["crush"] = [0, 1],
        ["trans"] = [0, 1], ["reverb"] = [0, 1], ["flanger"] = [0, 1], ["filtersweep"] = [0, 1], ["filter"] = [0],
    };

    public IReadOnlyList<string> Check(JsonElement script, string fileName)
    {
        var errors = new List<string>();
        if (script.GetProperty("name").GetString() != fileName) errors.Add("name differs from the file name");

        var sources = script.GetProperty("sources");
        int decks = script.GetProperty("decks").GetInt32();
        var frames = new Dictionary<int, long>();   // deck -> length of its loaded track or stems
        var stemDecks = new HashSet<int>();
        long rendered = 0;
        bool usesMaths = false;
        int index = -1;
        foreach (var step in script.GetProperty("steps").EnumerateArray())
        {
            index++;
            string op = step.GetProperty("op").GetString()!;
            int deck = step.TryGetProperty("deck", out var d) ? d.GetInt32() : 0;
            if (deck >= decks) errors.Add($"step {index}: deck {deck} of {decks}");
            switch (op)
            {
                case "render":
                    rendered += step.GetProperty("frames").GetInt64();
                    break;
                case "load_track":
                    if (Source(sources, step, "track", stems: false, index, errors) is { } track) frames[deck] = Length(track);
                    stemDecks.Remove(deck);
                    break;
                case "switch_to_stems":
                    if (!frames.ContainsKey(deck)) errors.Add($"step {index}: stems on an empty deck");
                    if (Source(sources, step, "stems", stems: true, index, errors) is { } stems)
                    {
                        frames[deck] = stems.GetProperty("parts").EnumerateArray().Min(Length);
                        stemDecks.Add(deck);
                    }
                    break;
                case "unload":
                    frames.Remove(deck);
                    stemDecks.Remove(deck);
                    break;
                case "seek":
                    if (step.GetProperty("sample").GetInt64() % 2 != 0) errors.Add($"step {index}: odd sample");
                    break;
                case "set_loop":
                    CheckLoop(step, deck, stemDecks, frames, index, errors);
                    break;
                case "set_effect_param":
                    string effect = step.GetProperty("effect").GetString()!;
                    int param = step.GetProperty("param").GetInt32();
                    if (param != 100 && !_params[effect].Contains(param)) errors.Add($"step {index}: {effect} has no parameter {param}");
                    usesMaths |= UsesMaths(effect, param, step.GetProperty("value"));
                    break;
            }
        }

        if (rendered == 0) errors.Add("renders nothing");
        if (rendered > MaxRenderFrames) errors.Add("renders more than ten seconds");
        string level = script.GetProperty("level").GetString()!;
        if (usesMaths != (level == "maths")) errors.Add($"level is {level} but the steps say {(usesMaths ? "maths" : "exact")}");
        return errors;
    }

    /// <summary>Whether this setting makes the render call the maths library (plan section 6.1, level C).</summary>
    private bool UsesMaths(string effect, int param, JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Number) return false;
        double v = value.GetDouble();
        return (effect, param) switch
        {
            ("filter", 0) => v != 0.5,
            ("crush", 0) or ("filtersweep", 0) => v != 0,
            ("trim", 1) => v > 0.5,
            ("trim", 2) => v != 0,
            _ => false,
        };
    }

    private JsonElement? Source(JsonElement sources, JsonElement step, string field, bool stems, int index, List<string> errors)
    {
        string name = step.GetProperty(field).GetString()!;
        if (!sources.TryGetProperty(name, out var source))
        {
            errors.Add($"step {index}: no source '{name}'");
            return null;
        }
        if ((source.GetProperty("kind").GetString() == "stems") != stems)
        {
            errors.Add($"step {index}: source '{name}' is the wrong kind for {field}");
            return null;
        }
        return source;
    }

    private long Length(JsonElement source) => source.GetProperty("frames").GetInt64();

    private void CheckLoop(JsonElement step, int deck, HashSet<int> stemDecks, Dictionary<int, long> frames, int index, List<string> errors)
    {
        if (!step.GetProperty("active").GetBoolean()) return;
        long start = step.GetProperty("start_sample").GetInt64(), end = step.GetProperty("end_sample").GetInt64();
        if (!stemDecks.Contains(deck)) errors.Add($"step {index}: a loop needs a stem deck");
        else if (end > frames[deck] * 2) errors.Add($"step {index}: the loop ends past the track");
        if (start % 2 != 0 || end % 2 != 0 || start >= end) errors.Add($"step {index}: bad loop bounds");
    }
}
