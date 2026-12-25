using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class SincReadVectors(VectorSignals signals) : IVectorUnit
{
    private const int LongFrames = 4096;
    private const int ShortFrames = 64;

    private readonly VectorSignals _signals = signals;

    public string Name => "sinc-read";

    public void Export(VectorUnitWriter writer)
    {
        float[] longSignal = _signals.Stereo(LongFrames, 1);
        float[] shortSignal = _signals.Stereo(ShortFrames, 2);
        string longFile = writer.Signal("long", longSignal);
        string shortFile = writer.Signal("short", shortSignal);
        var defaults = new VarispeedOptions();

        VectorSincRead Open(string name, VarispeedOptions? options = null) =>
            Reader(writer, name, longFile, longSignal, options ?? defaults);
        VectorSincRead OpenShort(string name) => Reader(writer, name, shortFile, shortSignal, defaults);

        foreach (float speed in (float[])[0.25f, 0.5f, 0.999f, 1f, 1.001f, 1.5f, 2f, 4f, 8f])
        {
            var read = Open($"forward-{speed.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            read.SrcFrame = 100.25;
            for (int i = 0; i < 3; i++) read.Read(384, speed, speed);
        }
        foreach (float speed in (float[])[0.25f, 1f, 2f, 8f])
        {
            var read = Open($"reverse-{speed.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            read.SrcFrame = 700.75;
            for (int i = 0; i < 4; i++) read.Read(256, -speed, -speed);
        }

        var parked = Open("parked");
        parked.SrcFrame = 1234.5;
        parked.Read(384, 0f, 0f);
        parked.Read(384, 0f, 0f);

        foreach (var (name, from, to) in new[]
                 {
                     ("ramp-up", 0f, 1f), ("ramp-through-zero", 1f, -1f), ("ramp-full-reverse-to-forward", -8f, 8f),
                     ("ramp-down", 8f, 0.5f), ("ramp-nudge", 1f, 1.08f),
                 })
        {
            var read = Open(name);
            read.SrcFrame = 2000;
            read.Read(512, from, to);
            read.Read(512, to, to);
        }

        // One ramp read in two calls, as a loop wrap does it.
        var split = Open("ramp-split");
        split.SrcFrame = 500;
        split.Read(200, 0.5f, 3f, rampOffset: 0, rampFrames: 700);
        split.Read(500, 0.5f, 3f, rampOffset: 200, rampFrames: 700);

        foreach (var (name, start, speed) in new[]
                 {
                     ("off-end", LongFrames - 20.0, 1.5f), ("fling-off-end", LongFrames - 700.0, 8f),
                     ("beyond-end", LongFrames + 100.0, 1.5f), ("reverse-from-beyond-end", LongFrames + 40.0, -1.5f),
                     ("negative-forward", -50.0, 1.5f), ("reverse-past-start", 40.0, -3f),
                 })
        {
            var read = Open(name);
            read.SrcFrame = start;
            read.Read(384, speed, speed);
            read.Read(384, speed, speed);
        }

        var boundary = Open("boundary");
        boundary.SrcFrame = 1400.5;
        boundary.BoundaryFrame = 1500;
        boundary.Read(256, 1.3f, 1.3f);

        var emptySource = Open("reverse-no-source-frames");
        emptySource.SrcFrame = 10;
        emptySource.MaxSrcFrame = -1;
        emptySource.BoundaryFrame = -1;
        emptySource.Read(64, -1f, -1f);

        foreach (var (name, from, to, start) in new[]
                 {
                     ("nan-start-speed", float.NaN, 1f, 100.0), ("nan-end-speed", 1f, float.NaN, 100.0),
                     ("too-fast", 9f, 9f, 100.0), ("too-fast-reverse", 1f, -9f, 100.0),
                     ("nan-position", 1f, 1f, double.NaN), ("huge-position", 1f, 1f, 1e12),
                     ("infinite-speed", float.PositiveInfinity, 1f, 100.0),
                 })
        {
            var read = Open(name);
            read.SrcFrame = start;
            read.Read(96, from, to);
        }

        var blocks = Open("block-sizes");
        blocks.SrcFrame = 300;
        foreach (int frames in (int[])[1, 7, 255, 256, 257, 1000]) blocks.Read(frames, 1.7f, 1.7f);

        foreach (var (name, start, speed) in new[]
                 {
                     ("short-forward", 0.0, 8f), ("short-reverse", 60.0, -8f), ("short-slow", 58.5, 0.3f),
                     ("short-stretched", 2.5, 3f),
                 })
        {
            var read = OpenShort(name);
            read.SrcFrame = start;
            read.Read(128, speed, speed);
        }

        var narrow = Open("max-speed-2", new VarispeedOptions { MaxSpeed = 2 });
        narrow.SrcFrame = 100;
        narrow.Read(300, 2f, 2f);
        narrow.Read(96, 3f, 3f);
    }

    private VectorSincRead Reader(VectorUnitWriter writer, string name, string file, float[] source, VarispeedOptions options)
    {
        var n = writer.Numbers;
        var one = writer.Case(name, new JsonObject
        {
            ["source"] = file,
            ["length"] = source.Length,
            ["maxSpeed"] = n.Of(options.MaxSpeed),
            ["sincTaps"] = options.SincTaps,
            ["sincPhases"] = options.SincPhases,
            ["sincCutoff"] = n.Of(options.SincCutoff),
            ["sincKaiserBeta"] = n.Of(options.SincKaiserBeta),
        });
        var wrapped = Options.Create(options);
        return new VectorSincRead(one, n, new PolyphaseSincReader(new SincKernel(wrapped), wrapped),
            new StereoBufferGrainSource(source), source.Length / 2 - 2);
    }
}
