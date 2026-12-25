using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.Interface.Bench.Vectors;

internal sealed class ScratchProviderVectors(VectorSignals signals) : IVectorUnit
{
    private const int Frames = 12_000;

    private readonly VectorSignals _signals = signals;

    public string Name => "scratch-provider";

    public void Export(VectorUnitWriter writer)
    {
        var n = writer.Numbers;
        float[] samples = _signals.Stereo(Frames, 6);
        string file = writer.Signal("source", samples);
        var varispeed = Options.Create(new VarispeedOptions());
        var keyLock = Options.Create(new KeyLockOptions());

        VectorProvider Open(string name, int? shorter = null)
        {
            int length = shorter ?? samples.Length;
            var one = writer.Case(name, new JsonObject
            {
                ["source"] = file,
                ["length"] = length,
                ["maxSpeed"] = n.Of(varispeed.Value.MaxSpeed),
                ["keyLockMinSpeed"] = n.Of(keyLock.Value.MinSpeed),
                ["keyLockMaxSpeed"] = n.Of(keyLock.Value.MaxSpeed),
            });
            return new VectorProvider(one, n, new ScratchDataProvider(samples, length, AudioFileDecoder.TargetSampleRate, varispeed,
                new KeyLockStretcher(keyLock), keyLock, new PolyphaseSincReader(new SincKernel(varispeed), varispeed)));
        }

        var steady = Open("steady");
        steady.Read(1024, 3);

        var seek = Open("seek-declick");
        seek.Read(960);
        seek.Seek(8000);
        seek.Read(200);
        seek.Read(960);
        seek.Seek(100);
        seek.Seek(4001);
        seek.Read(960);
        seek.Seek(-50);
        seek.Read(960);
        seek.Seek(10_000_000);
        seek.Read(960);

        var first = Open("seek-before-first-read");
        first.Seek(3000);
        first.Read(1024, 2);

        foreach (var (name, speed) in new[]
                 {
                     ("half", 0.5f), ("fast", 1.5f), ("double", 2f), ("reverse", -1f), ("reverse-double", -2f), ("held", 0f),
                     ("eight", 8f), ("clamped", 100f), ("clamped-reverse", -100f),
                 })
        {
            var run = Open($"speed-{name}");
            run.Seek(12_000);
            run.Speed(speed);
            run.Read(960, 3);
        }

        var ramps = Open("speed-ramps");
        ramps.Seek(10_000);
        ramps.Read(960);
        foreach (float speed in (float[])[1.5f, 0f, -4f, 1f, 1f, 1.001f])
        {
            ramps.Speed(speed);
            ramps.Read(960, 2);
        }

        var nan = Open("speed-nan");
        nan.Speed(1.25f);
        nan.Read(960);
        nan.Speed(float.NaN);
        nan.Read(960);

        var reverse = Open("reverse-past-start");
        reverse.Seek(1200);
        reverse.Speed(-8f);
        reverse.Read(960, 3);
        reverse.Speed(1f);
        reverse.Read(960, 2);

        var fling = Open("fling-off-end");
        fling.Seek(fling.Length - 3000);
        fling.Speed(8f);
        fling.Read(960, 3);
        fling.Speed(1f);
        fling.Read(960, 2);
        fling.Speed(-2f);
        fling.Read(960, 2);

        var ending = Open("end-of-track");
        ending.Seek(ending.Length - 300);
        ending.Read(1024, 3);

        var locked = Open("key-lock");
        locked.Read(960);
        locked.KeyLock(true);
        locked.Read(960);
        foreach (float speed in (float[])[1.06f, 1f, 1.5f, 3f, 1.2f, 0.4f, 0.5f, 2f])
        {
            locked.Speed(speed);
            locked.Read(960, 2);
        }
        locked.Seek(2000);
        locked.Read(960, 2);
        locked.KeyLock(false);
        locked.Read(960, 2);

        var lockedEnd = Open("key-lock-end");
        lockedEnd.KeyLock(true);
        lockedEnd.Speed(1.5f);
        lockedEnd.Seek(lockedEnd.Length - 3000);
        lockedEnd.Read(960, 4);

        var sizes = Open("buffer-sizes");
        sizes.Speed(1.3f);
        foreach (int size in (int[])[0, 2, 14, 510, 514, 4096]) sizes.Read(size);

        var shorter = Open("short-length", 8000);
        shorter.Seek(7000);
        shorter.Read(960, 2);
        shorter.Speed(1.5f);
        shorter.Seek(7000);
        shorter.Read(960, 2);
    }
}
