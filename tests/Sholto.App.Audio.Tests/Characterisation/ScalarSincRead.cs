using Sholto.App.Audio.Resampling;

namespace Sholto.App.Audio.Tests.Characterisation;

/// <summary>A lane-by-lane twin of <see cref="PolyphaseSincReader"/> at a steady speed, well inside the source: the
/// same two filters, lanes added in adjacent pairs, with the multiply-adds either rounded twice or fused.</summary>
internal sealed class ScalarSincRead(SincKernel kernel, float[] source, bool fused)
{
    private const int Lanes = 8;

    private readonly SincKernel _kernel = kernel;
    private readonly float[] _source = source;
    private readonly bool _fused = fused;

    public float[] Read(double start, float speed, int frames)
    {
        var output = new float[frames * 2];
        double position = start;
        for (int n = 0; n < frames; n++)
        {
            float width = Math.Abs(speed);
            if (width <= 1f) Frame(position, output, n * 2);
            else Stretched(position, width, output, n * 2);
            position = Math.Max(0.0, position + speed);
        }
        return output;
    }

    private float MultiplyAdd(float a, float b, float c) => _fused ? MathF.FusedMultiplyAdd(a, b, c) : a * b + c;

    private float Sum(float[] x) => ((x[0] + x[1]) + (x[2] + x[3])) + ((x[4] + x[5]) + (x[6] + x[7]));

    private void Frame(double position, float[] output, int at)
    {
        int i0 = (int)Math.Floor(position);
        float scaled = (float)(position - i0) * _kernel.Phases;
        int p = Math.Min((int)scaled, _kernel.Phases - 1);
        float t = scaled - p;
        int first = i0 - _kernel.Taps / 2 + 1;
        float[] left = new float[Lanes], right = new float[Lanes];
        for (int k = 0; k < _kernel.Taps; k++)
        {
            int row = p * _kernel.Taps + k, lane = k % Lanes;
            float weight = MultiplyAdd(_kernel.RowDeltas[row], t, _kernel.Rows[row]);
            left[lane] = MultiplyAdd(weight, _source[(first + k) * 2], left[lane]);
            right[lane] = MultiplyAdd(weight, _source[(first + k) * 2 + 1], right[lane]);
        }
        output[at] = Sum(left);
        output[at + 1] = Sum(right);
    }

    private void Stretched(double position, float width, float[] output, int at)
    {
        int half = _kernel.Taps / 2;
        float extent = half * width;
        int first = (int)Math.Floor(position - extent) + 1;
        int last = (int)Math.Floor(position + extent);
        int count = (last - first + Lanes) / Lanes * Lanes;
        float perFrame = _kernel.Phases / width;
        float x0 = (float)((first - position) * perFrame) + half * _kernel.Phases;
        float fineLast = _kernel.Fine.Length - 2;
        float[] weights = new float[Lanes], left = new float[Lanes], right = new float[Lanes];
        for (int k = 0; k < count; k++)
        {
            int lane = k % Lanes, block = k - lane;
            float x = MathF.Min(MathF.Max(MultiplyAdd(lane, perFrame, x0 + block * perFrame), 0f), fineLast);
            int j = (int)x;
            float w = MultiplyAdd(x - j, _kernel.Fine[j + 1] - _kernel.Fine[j], _kernel.Fine[j]);
            weights[lane] += w;
            left[lane] = MultiplyAdd(w, _source[(first + k) * 2], left[lane]);
            right[lane] = MultiplyAdd(w, _source[(first + k) * 2 + 1], right[lane]);
        }
        float total = Sum(weights);
        float scale = total != 0f ? 1f / total : 0f;
        output[at] = Sum(left) * scale;
        output[at + 1] = Sum(right) * scale;
    }
}
