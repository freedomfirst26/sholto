using System.Text.Json.Nodes;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Mixing;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class LimiterVectors(VectorSignals signals) : IVectorUnit
{
    private const int Frames = 4_096;

    private readonly VectorSignals _signals = signals;

    public string Name => "limiter";

    public void Export(VectorUnitWriter writer)
    {
        float[] hot = Spikes(_signals.Stereo(Frames, 8, 1.4f), 2);
        float[] quiet = _signals.Stereo(Frames, 9, 0.3f);
        float[] four = Spikes(_signals.Stereo(Frames * 2, 11, 1.2f), 4);
        string hotFile = writer.Signal("hot", hot);
        string quietFile = writer.Signal("quiet", quiet);
        string fourFile = writer.Signal("four", four);
        var staging = new GainStagingOptions();
        double ceiling = staging.LimiterCeilingDb, lookahead = staging.LimiterLookaheadMs, release = staging.LimiterReleaseMs;

        Case(writer, "default", hotFile, hot, 2, 0, ceiling, lookahead, release);
        Case(writer, "quiet", quietFile, quiet, 2, 0, ceiling, lookahead, release);
        Case(writer, "no-lookahead", hotFile, hot, 2, 0, ceiling, 0, release);
        Case(writer, "instant-release", hotFile, hot, 2, 0, ceiling, lookahead, 0);
        Case(writer, "long-lookahead", hotFile, hot, 2, 0, -6, 10, 5);
        Case(writer, "one-frame-lookahead", hotFile, hot, 2, 0, ceiling, 1.0 / 48, release);
        Case(writer, "four-channels-master", fourFile, four, 4, 0, ceiling, lookahead, release);
        Case(writer, "four-channels-cue", fourFile, four, 4, 2, ceiling, lookahead, release);
    }

    // Single samples far over the ceiling, on one side and then the other.
    private float[] Spikes(float[] samples, int channels)
    {
        for (int f = 100, k = 0; f * channels + channels <= samples.Length; f += 397, k++)
            samples[f * channels + k % channels] = k % 3 == 0 ? -3f : 2.5f;
        return samples;
    }

    private void Case(VectorUnitWriter writer, string name, string file, float[] input, int channels, int offset,
        double ceilingDb, double lookaheadMs, double releaseMs)
    {
        var n = writer.Numbers;
        var limiter = new PeakLimiter(AudioFileDecoder.TargetSampleRate, ceilingDb, lookaheadMs, releaseMs);
        var one = writer.Case(name, new JsonObject
        {
            ["input"] = file,
            ["channels"] = channels,
            ["offset"] = offset,
            ["ceilingDb"] = n.Of(ceilingDb),
            ["lookaheadMs"] = n.Of(lookaheadMs),
            ["releaseMs"] = n.Of(releaseMs),
            ["latencyFrames"] = limiter.LatencyFrames,
            ["ceiling"] = n.Of(limiter.Ceiling),
        });
        int cursor = 0;
        foreach (int frames in (int[])[1, 63, 960, 7, 960, 1105, 1000])
        {
            var buffer = input.AsSpan(cursor, frames * channels).ToArray();
            limiter.Process(buffer, channels, offset);
            var step = one.Step("process");
            step["frames"] = frames;
            step["inputOffset"] = cursor;
            step["out"] = one.Slice(buffer);
            cursor += frames * channels;
        }
    }
}
