using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decoding;

namespace Sholto.Interface.Bench.Soak;

/// <inheritdoc cref="ISoakAllocator"/>
public sealed class SoakAllocator(IOptions<SoakOptions> options) : ISoakAllocator
{
    // One in this many pieces of garbage takes a standing object's place, so that old objects point at new ones and die late.
    private const int ReplaceEvery = 16;

    private readonly SoakOptions _options = options.Value;
    private readonly ManualResetEventSlim _stop = new();
    private readonly Queue<byte[][]> _lasting = new();
    private readonly Queue<float[]> _tracks = new();
    private byte[][] _standing = [];
    private byte[]? _latest;
    private long _made;
    private Thread? _thread;

    public void Prepare(SoakLoad load)
    {
        if (load is SoakLoad.Garbage or SoakLoad.Heavy)
            _standing = Objects(_options.StandingBytes);
    }

    public void Start(SoakLoad load)
    {
        _stop.Reset();
        _thread = new Thread(() => Run(load)) { IsBackground = true, Name = "bench-soak-allocator" };
        _thread.Start();
    }

    public void Stop()
    {
        _stop.Set();
        _thread?.Join();
        _thread = null;
        _lasting.Clear();
        _tracks.Clear();
        _standing = [];
        _latest = null;
    }

    private void Run(SoakLoad load)
    {
        bool garbage = load is SoakLoad.Garbage or SoakLoad.Heavy;
        bool lasting = load is SoakLoad.Lasting or SoakLoad.Heavy;
        bool track = load is SoakLoad.Track or SoakLoad.Heavy;
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var nextLasting = TimeSpan.Zero;
        var nextTrack = TimeSpan.Zero;
        do
        {
            if (garbage) Churn();
            if (lasting && clock.Elapsed >= nextLasting)
            {
                _lasting.Enqueue(Objects(_options.LastingBytes));
                while (_lasting.Count > _options.LastingBatchesKept) _lasting.Dequeue();
                nextLasting += _options.LastingInterval;
            }
            if (track && clock.Elapsed >= nextTrack)
            {
                int length = (int)(_options.TrackArraySeconds * AudioFileDecoder.TargetSampleRate) * AudioFileDecoder.TargetChannels;
                _tracks.Enqueue(new float[length]);
                while (_tracks.Count > _options.TrackArraysKept) _tracks.Dequeue();
                nextTrack += _options.TrackArrayInterval;
            }
        }
        while (!_stop.Wait(_options.GarbageStep));
    }

    private void Churn()
    {
        int count = _options.GarbageBytesPerStep / _options.ObjectBytes;
        for (int i = 0; i < count; i++)
        {
            _latest = new byte[_options.ObjectBytes];
            if (++_made % ReplaceEvery == 0 && _standing.Length > 0)
                _standing[(int)(_made / ReplaceEvery % _standing.Length)] = _latest;
        }
    }

    private byte[][] Objects(long bytes)
    {
        var objects = new byte[bytes / _options.ObjectBytes][];
        for (int i = 0; i < objects.Length; i++) objects[i] = new byte[_options.ObjectBytes];
        return objects;
    }
}
