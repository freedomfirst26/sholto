using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class KeyLockVectors(VectorSignals signals) : IVectorUnit
{
    private const int Frames = 24_000;
    private const int StemFrames = 8_000;

    private readonly VectorSignals _signals = signals;

    public string Name => "key-lock";

    public void Export(VectorUnitWriter writer)
    {
        float[] samples = _signals.Stereo(Frames, 4);
        float[] gapped = _signals.WithSilence(Frames, 5, 4_000, 9_000);
        string file = writer.Signal("source", samples);
        string gappedFile = writer.Signal("gapped", gapped);
        var defaults = new KeyLockOptions();

        VectorKeyLock Open(string name, string source, float[] data, KeyLockOptions? options = null)
        {
            var setup = Setup(options ?? defaults);
            setup["sourceKind"] = "stereo";
            setup["source"] = source;
            setup["length"] = data.Length;
            return new VectorKeyLock(writer.Case(name, setup), writer.Numbers,
                new KeyLockStretcher(Options.Create(options ?? defaults)), new StereoBufferGrainSource(data));
        }

        foreach (float speed in (float[])[0.5f, 0.92f, 1f, 1.06f, 1.5f, 2f])
        {
            var run = Open($"speed-{speed.ToString(System.Globalization.CultureInfo.InvariantCulture)}", file, samples);
            run.Position = 100.5;
            for (int i = 0; i < 5; i++) run.Render(768, speed, speed);
        }

        var ramps = Open("ramps", file, samples);
        ramps.Position = 2000;
        ramps.Render(1000, 1f, 1.08f);
        ramps.Render(1000, 1.08f, 0.5f);
        ramps.Render(1000, 0.5f, 2f);

        var sizes = Open("block-sizes", file, samples);
        sizes.Position = 3000;
        foreach (int frames in (int[])[0, 1, 17, 767, 768, 769, 2048]) sizes.Render(frames, 1.2f, 1.2f);

        var reset = Open("reset", file, samples);
        reset.Position = 5000;
        reset.Render(500, 1.1f, 1.1f);
        reset.Reset();
        reset.Render(500, 1.1f, 1.1f);
        reset.Position = 12_000;
        reset.Render(1500, 1.1f, 1.1f);

        var ending = Open("near-end", file, samples);
        ending.Position = Frames - 1200;
        for (int i = 0; i < 4; i++) ending.Render(512, 2f, 2f);

        var past = Open("past-end", file, samples);
        past.Position = Frames + 10;
        past.Render(64, 1f, 1f);

        var start = Open("at-start", file, samples);
        start.Render(2000, 0.7f, 0.7f);

        var silence = Open("silence", gappedFile, gapped);
        silence.Position = 2500;
        for (int i = 0; i < 6; i++) silence.Render(1024, 1.3f, 1.3f);

        foreach (var (name, options) in new[]
                 {
                     ("tiny-window", new KeyLockOptions { WindowFrames = 64, SearchFrames = 8, CorrelationDecimation = 1 }),
                     ("no-search", new KeyLockOptions { WindowFrames = 512, SearchFrames = 0, CorrelationDecimation = 4 }),
                     ("coarse", new KeyLockOptions { WindowFrames = 256, SearchFrames = 100, CorrelationDecimation = 128 }),
                 })
        {
            var run = Open(name, file, samples, options);
            run.Position = 1000;
            run.Render(1500, 1.25f, 1.25f);
            run.Render(1500, 0.8f, 0.8f);
        }

        Stems(writer, defaults);
    }

    private void Stems(VectorUnitWriter writer, KeyLockOptions options)
    {
        var n = writer.Numbers;
        float[][] stems = [.. Enumerable.Range(0, 4).Select(s => _signals.Stereo(StemFrames, 20 + s, 0.25f))];
        string[] files = [.. stems.Select((s, i) => writer.Signal($"stem{i}", s))];
        var source = new StemMixGrainSource(stems[0], stems[1], stems[2], stems[3]);
        source.SetMix(1f, 0f, 0.5f, 1f, true, 2000, 3500, 256);

        var setup = Setup(options);
        setup["sourceKind"] = "stem";
        setup["stems"] = new JsonArray([.. files.Select(f => (JsonNode)f)]);
        setup["length"] = stems[0].Length;
        setup["mix"] = new JsonObject
        {
            ["gains"] = n.List(1, 0, 0.5, 1), ["looping"] = true, ["loopStartFrame"] = 2000, ["loopEndFrame"] = 3500,
            ["fadeFrames"] = 256,
        };
        var run = new VectorKeyLock(writer.Case("stem-loop", setup), n, new KeyLockStretcher(Options.Create(options)), source)
        {
            Position = 2800,
        };
        for (int i = 0; i < 5; i++) run.Render(768, 1.15f, 1.15f);
    }

    private JsonObject Setup(KeyLockOptions options) => new()
    {
        ["windowFrames"] = options.WindowFrames,
        ["searchFrames"] = options.SearchFrames,
        ["correlationDecimation"] = options.CorrelationDecimation,
    };
}
