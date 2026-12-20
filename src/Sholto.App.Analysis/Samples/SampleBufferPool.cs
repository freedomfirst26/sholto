using Microsoft.Extensions.Options;

namespace Sholto.App.Analysis.Samples;

/// <summary>Keeps released sample arrays and hands them out again, so a load reuses the arrays of the track it replaced instead
/// of allocating fresh ones. New arrays are never smaller than the largest seen, so the kept set converges on arrays that fit any
/// track in the set. Thread-safe; any thread but the audio thread.</summary>
public sealed class SampleBufferPool : ISampleBufferPool
{
    private readonly int _maxIdle;
    private readonly List<float[]> _idle = [];
    private readonly Lock _lock = new();
    private int _largest;

    public SampleBufferPool(IOptions<SampleBufferPoolOptions> options)
    {
        _maxIdle = Math.Max(0, options.Value.MaxIdleBuffers);
    }

    /// <summary>Arrays waiting to be reused.</summary>
    public int IdleCount
    {
        get { lock (_lock) return _idle.Count; }
    }

    /// <inheritdoc/>
    public SampleBuffer Rent(int minLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(minLength);
        int size;
        lock (_lock)
        {
            int best = -1;
            for (int i = 0; i < _idle.Count; i++)
            {
                if (_idle[i].Length >= minLength && (best < 0 || _idle[i].Length < _idle[best].Length)) best = i;
            }
            if (best >= 0)
            {
                var reused = _idle[best];
                _idle.RemoveAt(best);
                return new SampleBuffer(reused, minLength, this);
            }
            size = Math.Max(minLength, _largest);
            _largest = size;
        }
        return new SampleBuffer(GC.AllocateUninitializedArray<float>(size), minLength, this);
    }

    /// <inheritdoc/>
    public SampleBuffer Adopt(float[] samples)
    {
        lock (_lock) _largest = Math.Max(_largest, samples.Length);
        return new SampleBuffer(samples, samples.Length, this);
    }

    /// <inheritdoc/>
    public void Return(float[] array)
    {
        lock (_lock)
        {
            _idle.Add(array);
            if (_idle.Count <= _maxIdle) return;
            int smallest = 0;
            for (int i = 1; i < _idle.Count; i++)
                if (_idle[i].Length < _idle[smallest].Length) smallest = i;
            _idle.RemoveAt(smallest);
        }
    }
}
