namespace Sholto.TestSupport.Allocation;

/// <summary>
/// Runs a hot-path window several times and records the bytes the current thread allocated in each.
/// No warm-up of its own: the caller keeps its existing warm-up.
/// <para>The runtime hands a thread memory in blocks of about 8 KB, and the thread's counter is what it was handed less what is
/// left of its block. A background garbage collection, started by any thread, drops the block without taking the rest back off
/// the counter, so up to 8 KB appears in a window that allocated nothing. A blocking collection does adjust the counter and leaves
/// the thread with no block, so one runs before the first window and again after any window that allocated. A window
/// that allocates nothing then has nothing to miscount, and a real allocation of any size still counts.</para>
/// </summary>
public sealed class AllocationWindows(int count)
{
    private readonly int _count = count;

    public AllocationWindowsResult Measure(Action window)
    {
        var bytes = new long[_count];
        GiveUpAllocationBlock();
        for (var i = 0; i < bytes.Length; i++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            window();
            bytes[i] = GC.GetAllocatedBytesForCurrentThread() - before;
            if (bytes[i] != 0) GiveUpAllocationBlock();
        }
        return new AllocationWindowsResult(bytes);
    }

    // Generation 0 is enough, and unlike a full collection it does not make the shared array pools trim themselves.
    private void GiveUpAllocationBlock() => GC.Collect(0, GCCollectionMode.Forced, blocking: true);
}
