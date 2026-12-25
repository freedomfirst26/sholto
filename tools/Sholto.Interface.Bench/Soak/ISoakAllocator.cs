namespace Sholto.Interface.Bench.Soak;

/// <summary>The .NET allocations the soak runs against.</summary>
public interface ISoakAllocator
{
    /// <summary>Builds what stands in the heap for <paramref name="load"/>. Done for the control run too, so that the two runs
    /// differ only in the allocating thread.</summary>
    void Prepare(SoakLoad load);

    /// <summary>Starts the allocating thread.</summary>
    void Start(SoakLoad load);

    /// <summary>Stops the thread, if any, and lets go of everything.</summary>
    void Stop();
}
