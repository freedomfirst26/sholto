using Sholto.App.Dsp;

namespace Sholto.App.Audio.Mixing;

/// <summary>
/// A stereo-linked look-ahead peak limiter for one bus (two adjacent channels of the interleaved device buffer).
///
/// Per frame it works out the gain that would put that frame exactly on the ceiling (1 when it is under), keeps the lowest of
/// those over the last lookahead + 1 frames, lets that recover towards 1 with the release time constant, and averages it over
/// the lookahead window. The audio is delayed by the lookahead, so the averaged gain has finished falling by the time its peak
/// is played: every value in the average is at or under the peak's own gain, so the output never exceeds the ceiling, and the
/// gain moves in a smooth ramp instead of a step (no clicks, no added harmonics). Below the ceiling the gain is exactly 1 and the
/// bus is only delayed. A final clamp at the ceiling catches float rounding; it never acts on a real overshoot.
///
/// Audio thread only. Every buffer is allocated in the constructor; <see cref="Process"/> allocates nothing.
/// </summary>
public sealed class PeakLimiter
{
    private readonly float _ceiling;
    private readonly int _lookahead;
    private readonly float _releaseAlpha;

    // The delay line: _lookahead stereo frames.
    private readonly float[] _delay;
    private int _delayPos;

    // Sliding minimum over the last _lookahead + 1 frames: a monotonic deque in a ring (values rise front to back).
    private readonly float[] _minValues;
    private readonly long[] _minFrames;
    private int _minHead;
    private int _minCount;
    private long _frame;

    // Box average of the released gain over max(1, _lookahead) frames.
    private readonly float[] _box;
    private int _boxPos;
    private double _boxSum;

    private float _released = 1f;

    /// <param name="sampleRate">Frames per second of the bus.</param>
    /// <param name="ceilingDb">The most the bus may output, in dBFS.</param>
    /// <param name="lookaheadMs">Look-ahead (and added latency) in ms; 0 gives an instant-attack limiter with no delay.</param>
    /// <param name="releaseMs">Recovery time constant in ms.</param>
    public PeakLimiter(int sampleRate, double ceilingDb, double lookaheadMs, double releaseMs)
    {
        _ceiling = (float)ceilingDb.DbToGain();
        _lookahead = Math.Max(0, (int)Math.Round(lookaheadMs * sampleRate / 1000.0));
        _releaseAlpha = releaseMs <= 0 ? 1f : (float)(1.0 - Math.Exp(-1000.0 / (releaseMs * sampleRate)));
        _delay = new float[_lookahead * 2];
        int window = _lookahead + 1;
        _minValues = new float[window];
        _minFrames = new long[window];
        _box = new float[Math.Max(1, _lookahead)];
        _box.AsSpan().Fill(1f);
        _boxSum = _box.Length;
    }

    /// <summary>Frames of delay the limiter adds.</summary>
    public int LatencyFrames => _lookahead;

    /// <summary>The ceiling as a linear amplitude.</summary>
    public float Ceiling => _ceiling;

    /// <summary>Limits, in place, channels <paramref name="offset"/> and <paramref name="offset"/> + 1 of every frame of the
    /// interleaved <paramref name="buffer"/>.</summary>
    public void Process(Span<float> buffer, int channels, int offset)
    {
        int frames = buffer.Length / channels;
        int window = _minValues.Length;
        float ceiling = _ceiling;
        for (int f = 0; f < frames; f++)
        {
            int i = f * channels + offset;
            float l = buffer[i], r = buffer[i + 1];

            float peak = MathF.Max(MathF.Abs(l), MathF.Abs(r));
            float need = peak > ceiling ? ceiling / peak : 1f;
            PushMin(need, window);
            float held = _minValues[_minHead];

            float released = _released + (1f - _released) * _releaseAlpha;
            if (released > held) released = held;
            _released = released;

            _boxSum += released - _box[_boxPos];
            _box[_boxPos] = released;
            if (++_boxPos == _box.Length) _boxPos = 0;
            float gain = (float)(_boxSum / _box.Length);
            if (gain > 1f) gain = 1f;

            float outL, outR;
            if (_lookahead > 0)
            {
                int d = _delayPos * 2;
                outL = _delay[d];
                outR = _delay[d + 1];
                _delay[d] = l;
                _delay[d + 1] = r;
                if (++_delayPos == _lookahead) _delayPos = 0;
            }
            else
            {
                outL = l;
                outR = r;
            }

            if (gain < 1f)
            {
                outL *= gain;
                outR *= gain;
            }
            buffer[i] = Math.Clamp(outL, -ceiling, ceiling);
            buffer[i + 1] = Math.Clamp(outR, -ceiling, ceiling);
            _frame++;
        }
        // The running sum drifts by float rounding over hours; re-sum it once per buffer (a few dozen adds).
        double sum = 0;
        foreach (float g in _box) sum += g;
        _boxSum = sum;
    }

    /// <summary>Adds this frame's gain to the sliding minimum and drops what has left the window.</summary>
    private void PushMin(float value, int window)
    {
        // Drop from the front what has left the window [frame - window + 1, frame]; this leaves at most window - 1 entries.
        while (_minCount > 0 && _minFrames[_minHead] <= _frame - window)
        {
            _minHead = (_minHead + 1) % window;
            _minCount--;
        }
        // Drop from the back everything not lower than the new value: it can never be the minimum again.
        while (_minCount > 0)
        {
            int back = (_minHead + _minCount - 1) % window;
            if (_minValues[back] < value) break;
            _minCount--;
        }
        int slot = (_minHead + _minCount) % window;
        _minValues[slot] = value;
        _minFrames[slot] = _frame;
        _minCount++;
    }
}
