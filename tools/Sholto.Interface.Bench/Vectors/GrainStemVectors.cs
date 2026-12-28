using System.Text.Json.Nodes;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class GrainStemVectors(VectorSignals signals) : IVectorUnit
{
    private const int Frames = 3000;

    private readonly VectorSignals _signals = signals;

    public string Name => "grain-stem";

    public void Export(VectorUnitWriter writer)
    {
        float[][] stems = [.. Enumerable.Range(0, 4).Select(s => _signals.Stereo(Frames, 10 + s, 0.25f))];
        string[] files = [.. stems.Select((s, i) => writer.Signal($"stem{i}", s))];

        VectorStemGrain Open(string name, int length)
        {
            var source = new StemMixGrainSource(stems[0], stems[1], stems[2], stems[3], length);
            var one = writer.Case(name, new JsonObject
            {
                ["stems"] = new JsonArray([.. files.Select(f => (JsonNode)f)]), ["length"] = length, ["frameCount"] = source.FrameCount,
            });
            return new VectorStemGrain(one, writer.Numbers, source);
        }

        var straight = Open("straight", Frames * 2);
        straight.Read(0, 301);
        straight.Read(-20, 64);
        straight.Read(Frames - 30, 64);
        straight.Read(Frames + 5, 16);

        var gains = Open("gains", Frames * 2);
        foreach (var (a, b, c, d) in new[]
                 {
                     (0f, 0f, 0f, 0f), (1f, 0f, 0f, 0f), (0f, 1f, 0f, 1f), (0.5f, 0.25f, 0.75f, 0.1f), (1f, 1f, 1f, 1f),
                 })
        {
            gains.SetMix(a, b, c, d, false, 0, 0, 0);
            gains.Read(100, 67);
        }

        foreach (var (name, start, end, fade) in new[]
                 {
                     ("loop", 1000L, 1500L, 256), ("loop-no-fade", 1000L, 1500L, 0), ("loop-fade-clamped", 1000L, 1100L, 256),
                     ("loop-tiny", 1000L, 1010L, 4), ("loop-tail-past-end", 2500L, 2990L, 256), ("loop-empty", 1000L, 1000L, 256),
                     ("loop-backwards", 1500L, 1000L, 256),
                 })
        {
            var loop = Open(name, Frames * 2);
            loop.SetMix(1f, 0.5f, 1f, 0.8f, true, start, end, fade);
            loop.Read(end - 100, 500);
            loop.Read(end, 64);
            loop.Read(end + 3, 700);
            loop.Read(start - 50, 100);
        }

        var shortened = Open("short-length", 4001);
        shortened.Read(1960, 80);
    }
}
