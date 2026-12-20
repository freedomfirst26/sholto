namespace Sholto.Interface.Bench.LoadStall;

/// <summary>Reads the garbage collector's counters.</summary>
public interface IGcMeter
{
    /// <summary>The counters now.</summary>
    GcSnapshot Take();
}
