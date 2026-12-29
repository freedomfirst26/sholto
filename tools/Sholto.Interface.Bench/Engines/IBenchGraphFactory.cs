namespace Sholto.Interface.Bench.Engines;

/// <summary>Composes what Bench runs its engine commands on.</summary>
public interface IBenchGraphFactory
{
    BenchGraph Create();
}
