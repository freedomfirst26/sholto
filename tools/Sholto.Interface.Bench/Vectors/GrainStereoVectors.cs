using System.Text.Json.Nodes;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class GrainStereoVectors(VectorSignals signals) : IVectorUnit
{
    private readonly VectorSignals _signals = signals;

    public string Name => "grain-stereo";

    public void Export(VectorUnitWriter writer)
    {
        float[] samples = _signals.Stereo(512, 3);
        string file = writer.Signal("source", samples);

        foreach (var (name, length) in new[] { ("whole", samples.Length), ("short-length", 600), ("odd-length", 601), ("empty", 0) })
        {
            var source = new StereoBufferGrainSource(samples, length);
            var one = writer.Case(name, new JsonObject
            {
                ["source"] = file, ["length"] = length, ["frameCount"] = source.FrameCount,
            });
            foreach (var (start, frames) in new (long, int)[]
                     {
                         (0, 64), (-10, 64), (-100, 64), (-64, 64), (290, 32), (500, 64), (512, 16), (10_000, 16),
                         (-5_000_000_000, 16), (5_000_000_000, 16), (-16, 600),
                     })
            {
                var buffer = new float[frames * 2];
                buffer.AsSpan().Fill(9f);
                source.ReadFrames(start, buffer);
                var step = one.Step("read");
                step["startFrame"] = start;
                step["frames"] = frames;
                step["out"] = one.Slice(buffer);
            }
        }
    }
}
