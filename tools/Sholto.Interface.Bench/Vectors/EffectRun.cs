using System.Text.Json.Nodes;
using Sholto.App.Audio.Effects;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>One effect case: the real effect, and where it has got to in the input signal.</summary>
internal sealed class EffectRun(VectorCase recording, VectorNumbers numbers, DeckEffect effect, float[] input, int channels,
    TransClock? clock)
{
    private readonly VectorCase _recording = recording;
    private readonly VectorNumbers _numbers = numbers;
    private readonly DeckEffect _effect = effect;
    private readonly float[] _input = input;
    private readonly int _channels = channels;
    private readonly TransClock? _clock = clock;
    private int _cursor;

    public void Set(int id, double value)
    {
        _effect.SetParam(id, value);
        var step = _recording.Step("set_param");
        step["id"] = id;
        step["value"] = _numbers.Of(value);
    }

    public void Tempo(double bpm)
    {
        ((ITempoSyncedEffect)_effect).SetTempo(bpm);
        _recording.Step("set_tempo")["bpm"] = _numbers.Of(bpm);
    }

    public void Grid(double? anchorSec, double beatPeriodSec)
    {
        ((TransEffect)_effect).SetGrid(anchorSec, beatPeriodSec);
        var step = _recording.Step("set_grid");
        step["anchorSec"] = anchorSec is { } a ? _numbers.Of(a) : null;
        step["beatPeriodSec"] = _numbers.Of(beatPeriodSec);
    }

    public void Clock(long positionFrames, float speed)
    {
        var clock = _clock ?? throw new InvalidOperationException("this case has no clock");
        clock.PositionFrames = positionFrames;
        clock.Speed = speed;
        var step = _recording.Step("set_clock");
        step["positionFrames"] = positionFrames;
        step["speed"] = _numbers.Of(speed);
    }

    public void Reset()
    {
        _effect.RequestReset();
        _recording.Step("reset");
    }

    /// <summary>One buffer of each size, in order.</summary>
    public void Process(params int[] sizes)
    {
        foreach (int frames in sizes)
        {
            int count = frames * _channels;
            if (_cursor + count > _input.Length) _cursor = 0;
            var buffer = _input.AsSpan(_cursor, count).ToArray();
            _effect.Process(buffer, _channels);

            JsonObject step = _recording.Step("process");
            step["frames"] = frames;
            step["inputOffset"] = _cursor;
            step["out"] = _recording.Slice(buffer);
            _cursor += count;
        }
    }
}
