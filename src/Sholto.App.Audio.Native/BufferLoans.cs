using System.Runtime.InteropServices;
using Sholto.App.Analysis.Pooling;

namespace Sholto.App.Audio.Native;

/// <summary>The buffers the library holds. A loan ends in exactly three ways: its release event was polled, the call
/// that would have lent it failed, or the engine has been destroyed. Nothing else (unload, a later load, a fault) ends
/// one. Not thread-safe: <see cref="NativeEngineSession"/> calls it under its gate.</summary>
internal sealed unsafe class BufferLoans
{
    private readonly Dictionary<ulong, BufferLoan> _out = [];
    private ulong _lastId;

    public int Outstanding => _out.Count;

    /// <summary>Pins <paramref name="buffer"/>, keeps a reference of its own to it and names the loan.</summary>
    public sh_buffer Lend(PooledBuffer<float> buffer, int sampleCount)
    {
        var pin = GCHandle.Alloc(buffer.Segment.Array, GCHandleType.Pinned);
        buffer.Retain();
        ulong id = ++_lastId;
        _out.Add(id, new BufferLoan(buffer, pin));
        return new sh_buffer
        {
            id = id,
            samples = (float*)pin.AddrOfPinnedObject(),
            sample_count = (ulong)(sampleCount & ~1),
        };
    }

    /// <summary>Unpins and gives the reference back; an id that is not out is ignored.</summary>
    public void End(ulong id)
    {
        if (!_out.Remove(id, out var loan)) return;
        loan.Pin.Free();
        loan.Buffer.Release();
    }

    /// <summary>Only once <c>sh_engine_destroy</c> has returned.</summary>
    public void EndAll()
    {
        foreach (var id in _out.Keys.ToArray()) End(id);
    }
}
