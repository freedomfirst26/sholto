namespace Sholto.Interface.Bench.Tests.LoadStall;

/// <summary>The real-time load-stall tests run on their own, not alongside the assembly's other tests.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LoadStallCollection
{
    public const string Name = "load-stall (real time)";
}
