using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class HandoverVectors(VectorSignals signals) : IVectorUnit
{
    private const int Frames = 8_000;

    private readonly VectorSignals _signals = signals;

    public string Name => "handover";

    public void Export(VectorUnitWriter writer)
    {
        float[] samples = _signals.Stereo(Frames, 7);
        string file = writer.Signal("source", samples);
        float[][] stems = [.. Enumerable.Range(0, 4).Select(s => _signals.Stereo(Frames, 40 + s, 0.25f))];
        string[] files = [.. stems.Select((s, i) => writer.Signal($"stem{i}", s))];
        var varispeed = Options.Create(new VarispeedOptions());
        var keyLock = Options.Create(new KeyLockOptions());
        var loop = Options.Create(new LoopOptions());

        VectorHandover Open(string name)
        {
            var one = writer.Case(name, new JsonObject
            {
                ["source"] = file,
                ["length"] = samples.Length,
                ["stems"] = new JsonArray([.. files.Select(f => (JsonNode)f)]),
                ["stemLength"] = Frames * 2,
                ["loopFadeMs"] = writer.Numbers.Of(loop.Value.FadeMs),
            });
            var scratch = new ScratchDataProvider(samples, AudioFileDecoder.TargetSampleRate, varispeed,
                new KeyLockStretcher(keyLock), keyLock, new PolyphaseSincReader(new SincKernel(varispeed), varispeed));
            var mixed = new StemMixDataProvider(new StemSamples(stems[0], stems[1], stems[2], stems[3]),
                AudioFileDecoder.TargetSampleRate, loop, varispeed, new KeyLockStretcher(keyLock), keyLock,
                new PolyphaseSincReader(new SincKernel(varispeed), varispeed));
            return new VectorHandover(one, writer.Numbers, new HandoverFeed(scratch), scratch, mixed);
        }

        var playing = Open("playing");
        playing.Feed.Read(960, 2);
        playing.Stems.Gain(1, 0f);
        playing.HandOver(now: false);
        playing.Feed.Read(960, 3);

        var paused = Open("paused");
        paused.Feed.Read(960);
        paused.HandOver(now: true);
        paused.Feed.Read(960, 2);

        var unread = Open("before-first-read");
        unread.HandOver(now: true);
        unread.Feed.Read(960, 2);

        var sought = Open("pending-seek");
        sought.Feed.Read(960);
        sought.Feed.Seek(5001);
        sought.HandOver(now: false);
        sought.Feed.Read(960, 2);

        foreach (var (name, speed, locked) in new[] { ("vinyl", 1.3f, false), ("key-lock", 1.3f, true), ("reverse", -1f, false) })
        {
            var run = Open(name);
            run.Scratch.KeyLock(locked);
            run.Scratch.Speed(speed);
            run.Feed.Seek(6000);
            run.Feed.Read(960, 2);
            run.Stems.KeyLock(locked);
            run.Stems.Speed(speed);
            run.HandOver(now: false);
            run.Feed.Read(960, 3);
        }
    }
}
