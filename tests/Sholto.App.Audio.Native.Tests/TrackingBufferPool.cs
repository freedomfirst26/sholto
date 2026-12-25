using Sholto.App.Analysis.Pooling;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>A pool that only notes which arrays have come back to it.</summary>
internal sealed class TrackingBufferPool : IBufferPool<float>
{
    public List<float[]> Returned { get; } = [];
    public int MaxPooledLength => int.MaxValue;
    public PooledBuffer<float> Rent(int minLength) => Adopt(new float[minLength]);
    public PooledBuffer<float> Adopt(float[] array) => new(array, array.Length, this);
    public void Return(float[] array) => Returned.Add(array);
}
