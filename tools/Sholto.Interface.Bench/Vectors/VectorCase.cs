using System.Text.Json.Nodes;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>One case being recorded: its setup, its steps in order, and everything they produced.</summary>
internal sealed class VectorCase(string name, JsonObject setup)
{
    public string Name { get; } = name;

    public JsonObject Setup { get; } = setup;

    public JsonArray Steps { get; } = new();

    public List<float> Output { get; } = [];

    public JsonObject Step(string op)
    {
        var step = new JsonObject { ["op"] = op };
        Steps.Add(step);
        return step;
    }

    /// <summary>Appends <paramref name="samples"/> to the case's output and returns where they are.</summary>
    public JsonObject Slice(ReadOnlySpan<float> samples)
    {
        var slice = new JsonObject { ["offset"] = Output.Count, ["count"] = samples.Length };
        Output.AddRange(samples);
        return slice;
    }
}
