namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Reads the runtime's own GC counters (<see cref="GC"/> is a framework static).</summary>
public sealed class GcMeter : IGcMeter
{
    /// <inheritdoc/>
    public GcSnapshot Take() => new(GC.GetTotalPauseDuration(), GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2),
        GC.GetTotalAllocatedBytes(precise: false));
}
