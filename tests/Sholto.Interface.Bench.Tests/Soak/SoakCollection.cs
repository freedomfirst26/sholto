namespace Sholto.Interface.Bench.Tests.Soak;

/// <summary>The real-time soak runs on its own, not alongside the assembly's other tests.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SoakCollection
{
    public const string Name = "soak (real time)";
}
