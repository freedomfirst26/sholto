using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Sholto.App.Audio.Decoding;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>Writes one unit's folder: its input signals, one output file per case, and the index.</summary>
internal sealed class VectorUnitWriter(string folder, string unit, VectorNumbers numbers)
{
    private readonly string _folder = folder;
    private readonly string _unit = unit;
    private readonly List<VectorCase> _cases = [];
    private readonly JsonSerializerOptions _json = new() { WriteIndented = true, NewLine = "\n" };

    public VectorNumbers Numbers { get; } = numbers;

    /// <summary>Writes an input signal and returns the file name the index refers to it by.</summary>
    public string Signal(string name, float[] samples)
    {
        string file = name + ".in.f32";
        Write(file, samples);
        return file;
    }

    public VectorCase Case(string name, JsonObject setup)
    {
        if (_cases.Any(c => c.Name == name)) throw new InvalidOperationException($"{_unit}: two cases named {name}");
        var added = new VectorCase(name, setup);
        _cases.Add(added);
        return added;
    }

    public void Save()
    {
        var cases = new JsonArray();
        foreach (var one in _cases)
        {
            var node = new JsonObject { ["name"] = one.Name, ["setup"] = one.Setup };
            if (one.Output.Count > 0)
            {
                string file = one.Name + ".out.f32";
                Write(file, CollectionsMarshal.AsSpan(one.Output));
                node["output"] = file;
            }
            node["steps"] = one.Steps;
            cases.Add(node);
        }

        var index = new JsonObject
        {
            ["format"] = 1,
            ["unit"] = _unit,
            ["sampleRate"] = AudioFileDecoder.TargetSampleRate,
            ["cases"] = cases,
        };
        File.WriteAllText(Path.Combine(_folder, "index.json"), index.ToJsonString(_json) + "\n");
    }

    // The format is little-endian, which is what every machine Sholto runs on is.
    private void Write(string file, ReadOnlySpan<float> samples) =>
        File.WriteAllBytes(Path.Combine(_folder, file), MemoryMarshal.AsBytes(samples).ToArray());
}
