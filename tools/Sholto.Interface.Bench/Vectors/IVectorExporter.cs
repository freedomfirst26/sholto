namespace Sholto.Interface.Bench.Vectors;

/// <summary>Writes every unit's reference vectors.</summary>
public interface IVectorExporter
{
    /// <summary>Writes one folder per unit under <paramref name="directory"/>, replacing those folders and nothing else.</summary>
    VectorSummary Export(string directory);
}
