using Microsoft.Extensions.Options;

namespace Sholto.Interface.Bench.Scratch;

public sealed class ScratchMeter(IOptions<ScratchProbeOptions> options) : IScratchMeter
{
    private readonly ScratchProbeOptions _options = options.Value;

    public ScratchProbeResult Measure(ScratchProbeCase wind, IReadOnlyList<float> output, double[] position, int sampleRate,
        int from, int to, int? stopFrom)
    {
        int block = _options.BlockFrames;
        var rates = new List<double>();
        double wrongWay = 0, stall = 0, silent = 0, maxStep = 0;
        double sign = Math.Sign(wind.Rate);
        double stallBelow = Math.Abs(wind.Rate) * _options.StallFraction;
        double blockMs = block * 1000.0 / sampleRate;
        for (int b = from; b + block <= to; b += block)
        {
            // A paused deck between strokes renders exact silence, which is not a position.
            if (output.Skip(b).Take(block).All(x => x == 0f))
            {
                silent += blockMs;
                continue;
            }
            double v = (position[b + block - 1] - position[b]) / (block - 1);
            rates.Add(v);
            if (v * sign < -stallBelow) wrongWay += blockMs;
            else if (v * sign < stallBelow) stall += blockMs;
        }
        for (int n = from + 1; n < to; n++)
            if (output[n] != 0f && output[n - 1] != 0f)
                maxStep = Math.Max(maxStep, Math.Abs(position[n] - position[n - 1]));

        double mean = rates.Count > 0 ? rates.Average() : 0;
        double variance = rates.Count > 0 ? rates.Sum(r => (r - mean) * (r - mean)) / rates.Count : 0;
        double jitter = Math.Abs(mean) > 1e-9 ? Math.Sqrt(variance) / Math.Abs(mean) : double.PositiveInfinity;
        double? stopMs = null;
        if (stopFrom is { } stopAt)
        {
            double stopBelow = Math.Abs(wind.Rate) * _options.StopFraction;
            for (int b = stopAt; b + block <= position.Length; b += block)
            {
                double v = (position[b + block - 1] - position[b]) / (block - 1);
                if (Math.Abs(v) < stopBelow)
                {
                    stopMs = (b - stopAt) * blockMs / block;
                    break;
                }
            }
        }
        return new ScratchProbeResult(wind, mean, jitter, wrongWay, stall, silent, maxStep, stopMs, rates);
    }
}
