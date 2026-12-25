using System.Text.Json.Nodes;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using SoundFlow.Interfaces;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>Records the calls on a playback provider (a scratch or stem provider, or the handover feed over them).</summary>
internal sealed class VectorProvider
{
    private readonly VectorCase _recording;
    private readonly VectorNumbers _numbers;
    private readonly ISoundDataProvider _provider;
    private readonly string? _target;
    private bool _ended;

    public VectorProvider(VectorCase recording, VectorNumbers numbers, ISoundDataProvider provider, string? target = null)
    {
        _recording = recording;
        _numbers = numbers;
        _provider = provider;
        _target = target;
        _provider.EndOfStreamReached += (_, _) => _ended = true;
    }

    public int Length => _provider.Length;

    public void Speed(float speed)
    {
        if (_provider is ScratchDataProvider scratch) scratch.SetSpeed(speed);
        else ((StemMixDataProvider)_provider).SetSpeed(speed);
        Step("set_speed")["speed"] = _numbers.Of(speed);
    }

    public void KeyLock(bool on)
    {
        if (_provider is ScratchDataProvider scratch) scratch.SetKeyLock(on);
        else ((StemMixDataProvider)_provider).SetKeyLock(on);
        Step("set_key_lock")["on"] = on;
    }

    public void Gain(int stem, float gain)
    {
        ((StemMixDataProvider)_provider).SetGain(stem, gain);
        var step = Step("set_gain");
        step["stem"] = stem;
        step["gain"] = _numbers.Of(gain);
    }

    public void Loop(long? start, long? end)
    {
        ((StemMixDataProvider)_provider).SetLoop(start is { } s && end is { } e ? new LoopRegion(s, e) : null);
        var step = Step("set_loop");
        step["start"] = start is { } a ? JsonValue.Create(a) : null;
        step["end"] = end is { } b ? JsonValue.Create(b) : null;
    }

    public void Tail(long loopEndSample)
    {
        ((StemMixDataProvider)_provider).BuildLoopTail(loopEndSample);
        Step("build_loop_tail")["loopEndSample"] = loopEndSample;
    }

    public void Seek(int offset)
    {
        _provider.Seek(offset);
        var step = Step("seek");
        step["offset"] = offset;
        step["position"] = _provider.Position;
    }

    public void Read(int samples, int times = 1)
    {
        for (int i = 0; i < times; i++)
        {
            var buffer = new float[samples];
            _ended = false;
            int returned = _provider.ReadBytes(buffer);
            var step = Step("read");
            step["samples"] = samples;
            step["returned"] = returned;
            step["position"] = _provider.Position;
            if (_target != "feed") step["endOfStream"] = _ended;
            step["out"] = _recording.Slice(buffer);
        }
    }

    private JsonObject Step(string op)
    {
        var step = _recording.Step(op);
        if (_target is not null) step["target"] = _target;
        return step;
    }
}
