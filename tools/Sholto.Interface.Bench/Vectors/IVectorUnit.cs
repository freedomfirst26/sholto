namespace Sholto.Interface.Bench.Vectors;

/// <summary>One ported unit: drives the real C# class and records what went in and what came out.</summary>
internal interface IVectorUnit
{
    /// <summary>The unit's folder name.</summary>
    string Name { get; }

    void Export(VectorUnitWriter writer);
}
