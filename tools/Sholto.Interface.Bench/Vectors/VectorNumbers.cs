using System.Text.Json.Nodes;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>Numbers as the vector index writes them: JSON has no NaN or infinity, so those are strings.</summary>
internal sealed class VectorNumbers
{
    public JsonNode Of(double value)
    {
        if (double.IsNaN(value)) return JsonValue.Create("NaN");
        if (double.IsPositiveInfinity(value)) return JsonValue.Create("Infinity");
        if (double.IsNegativeInfinity(value)) return JsonValue.Create("-Infinity");
        return JsonValue.Create(value);
    }

    public JsonArray List(params double[] values) => new([.. values.Select(Of)]);
}
