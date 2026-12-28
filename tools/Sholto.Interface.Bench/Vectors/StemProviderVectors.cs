using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class StemProviderVectors(VectorSignals signals) : IVectorUnit
{
    private const int Frames = 8_000;

    private readonly VectorSignals _signals = signals;

    public string Name => "stem-provider";

    public void Export(VectorUnitWriter writer)
    {
        var n = writer.Numbers;
        float[][] stems = [.. Enumerable.Range(0, 4).Select(s => _signals.Stereo(Frames, 30 + s, 0.25f))];
        string[] files = [.. stems.Select((s, i) => writer.Signal($"stem{i}", s))];
        var varispeed = Options.Create(new VarispeedOptions());
        var keyLock = Options.Create(new KeyLockOptions());

        VectorProvider Open(string name, double? fadeMs = null)
        {
            var loop = new LoopOptions();
            if (fadeMs is { } ms) loop.FadeMs = ms;
            var one = writer.Case(name, new JsonObject
            {
                ["stems"] = new JsonArray([.. files.Select(f => (JsonNode)f)]),
                ["length"] = Frames * 2,
                ["loopFadeMs"] = n.Of(loop.FadeMs),
                ["maxSpeed"] = n.Of(varispeed.Value.MaxSpeed),
                ["keyLockMinSpeed"] = n.Of(keyLock.Value.MinSpeed),
                ["keyLockMaxSpeed"] = n.Of(keyLock.Value.MaxSpeed),
            });
            return new VectorProvider(one, n, new StemMixDataProvider(new StemSamples(stems[0], stems[1], stems[2], stems[3]),
                AudioFileDecoder.TargetSampleRate, Options.Create(loop), varispeed, new KeyLockStretcher(keyLock), keyLock,
                new PolyphaseSincReader(new SincKernel(varispeed), varispeed)));
        }

        var steady = Open("steady");
        steady.Read(1022, 3);

        var gains = Open("gains");
        gains.Read(960);
        foreach (int stem in (int[])[0, 1, 2, 3])
        {
            gains.Gain(stem, 0f);
            gains.Read(960);
        }
        gains.Gain(1, 1f);
        gains.Read(960);
        gains.Gain(0, 0.5f);
        gains.Gain(3, 0.3f);
        gains.Read(960);

        var seek = Open("seek-declick");
        seek.Read(960);
        seek.Seek(8001);
        seek.Read(200);
        seek.Read(960);
        seek.Seek(-10);
        seek.Read(960);
        seek.Seek(10_000_000);
        seek.Read(960);

        var speeds = Open("speeds");
        speeds.Gain(1, 0.4f);
        speeds.Seek(6000);
        foreach (float speed in (float[])[1f, 1.5f, 0.5f, 0f, -1f, -3f, 1f, float.NaN, 100f])
        {
            speeds.Speed(speed);
            speeds.Read(960, 2);
        }

        var reverse = Open("reverse-past-start");
        reverse.Seek(1200);
        reverse.Speed(-8f);
        reverse.Read(960, 3);

        var fling = Open("fling-off-end");
        fling.Seek(Frames * 2 - 3000);
        fling.Speed(8f);
        fling.Read(960, 3);
        fling.Speed(1f);
        fling.Read(960, 2);

        var ending = Open("end-of-track");
        ending.Seek(Frames * 2 - 300);
        ending.Read(1024, 3);

        var wrap = Open("loop-wrap");
        wrap.Tail(4000);
        wrap.Loop(2000, 4000);
        wrap.Seek(2000);
        wrap.Read(1024, 6);
        wrap.Loop(null, null);
        wrap.Read(1024, 2);

        var noTail = Open("loop-no-tail");
        noTail.Loop(2000, 2800);
        noTail.Seek(2400);
        noTail.Read(1024, 3);

        var tiny = Open("loop-many-wraps");
        tiny.Tail(2064);
        tiny.Loop(2000, 2064);
        tiny.Seek(2000);
        tiny.Read(2048, 3);

        var seam = Open("loop-fade-across-buffers");
        seam.Tail(4000);
        seam.Loop(2000, 4000);
        seam.Seek(3800);
        seam.Read(300, 4);

        var halved = Open("loop-halved-behind-playhead");
        halved.Tail(6000);
        halved.Loop(2000, 6000);
        halved.Seek(2000);
        halved.Read(1024, 3);
        halved.Tail(4000);
        halved.Loop(2000, 4000);
        halved.Read(1024, 3);

        var before = Open("loop-ahead-of-playhead");
        before.Tail(5000);
        before.Loop(3000, 5000);
        before.Read(1024, 7);

        var past = Open("loop-seek-past-end");
        past.Tail(4000);
        past.Loop(2000, 4000);
        past.Seek(9000);
        past.Read(1024, 2);

        var vinyl = Open("loop-vinyl-speed");
        vinyl.Tail(4000);
        vinyl.Loop(2000, 4000);
        vinyl.Seek(3000);
        foreach (float speed in (float[])[1.37f, 0.7f, 8f, -1f, 1f])
        {
            vinyl.Speed(speed);
            vinyl.Read(1024, 3);
        }

        var locked = Open("key-lock");
        locked.KeyLock(true);
        locked.Read(960);
        foreach (float speed in (float[])[1.1f, 0.8f, 3f, 1f, 1.5f])
        {
            locked.Speed(speed);
            locked.Read(960, 2);
        }
        locked.Gain(1, 0f);
        locked.Read(960, 2);
        locked.Seek(1000);
        locked.Read(960, 2);
        locked.KeyLock(false);
        locked.Read(960, 2);

        var lockedLoop = Open("key-lock-loop");
        lockedLoop.KeyLock(true);
        lockedLoop.Tail(6000);
        lockedLoop.Loop(3000, 6000);
        lockedLoop.Seek(4000);
        lockedLoop.Speed(1.1f);
        lockedLoop.Read(2048, 4);
        lockedLoop.Speed(0.6f);
        lockedLoop.Read(2048, 4);
        lockedLoop.Tail(3200);
        lockedLoop.Loop(3000, 3200);
        lockedLoop.Read(2048, 2);

        var lockedEnd = Open("key-lock-end");
        lockedEnd.KeyLock(true);
        lockedEnd.Speed(1.5f);
        lockedEnd.Seek(Frames * 2 - 3000);
        lockedEnd.Read(960, 4);

        var nearEnd = Open("loop-short-tail");
        nearEnd.Tail(Frames * 2 - 100);
        nearEnd.Loop(Frames * 2 - 2000, Frames * 2 - 100);
        nearEnd.Seek(Frames * 2 - 600);
        nearEnd.Read(1024, 4);

        var atEnd = Open("loop-to-track-end");
        atEnd.Tail(Frames * 2);
        atEnd.Loop(Frames * 2 - 2000, Frames * 2);
        atEnd.Seek(Frames * 2 - 600);
        atEnd.Read(1024, 4);

        foreach (var (name, fadeMs) in new[] { ("loop-fade-minimum", 0.0), ("loop-fade-maximum", 200.0) })
        {
            var faded = Open(name, fadeMs);
            faded.Tail(4000);
            faded.Loop(2000, 4000);
            faded.Seek(3600);
            faded.Read(1024, 5);
        }

        var scratched = Open("loop-set-during-scratch");
        scratched.Seek(2600);
        scratched.Speed(-2f);
        scratched.Read(960);
        scratched.Tail(4000);
        scratched.Loop(2000, 4000);
        scratched.Read(960, 2);
        scratched.Speed(2f);
        scratched.Read(960, 3);
    }
}
