namespace Sholto.Interface.Bench.Engines;

/// <summary>Composes the graph of an engine other than the one Bench is composed over.</summary>
public interface IBenchGraphFactory
{
    BenchGraph Create();
}
