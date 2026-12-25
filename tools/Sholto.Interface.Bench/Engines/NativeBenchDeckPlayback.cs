using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Native;
using Sholto.App.Audio.Playback;

namespace Sholto.Interface.Bench.Engines;

/// <summary>A deck of the Rust engine as Bench loads one. Bench and its scenarios load from a path
/// (<see cref="IStreamingDeckPlayback"/>), which the app's native deck does not do: this decodes the whole file and loads
/// that. Everything else is the native deck's own.</summary>
internal sealed class NativeBenchDeckPlayback(NativeDeckPlayback inner, IAudioFileDecoder decoder) : IStreamingDeckPlayback
{
    private readonly IAudioFileDecoder _decoder = decoder;

    public NativeDeckPlayback Inner { get; } = inner;

    public long LoadStreaming(string filePath)
    {
        var samples = _decoder.Decode(filePath);
        Inner.LoadTrack(new AudioSamples(new PooledBuffer<float>(samples), AudioFileDecoder.TargetSampleRate,
            AudioFileDecoder.TargetChannels));
        return samples.Length / AudioFileDecoder.TargetChannels;
    }

    public bool IsReady => Inner.IsReady;
    public bool IsLoaded => Inner.IsLoaded;
    public bool IsPlaying => Inner.IsPlaying;
    public bool HasStems => Inner.HasStems;
    public bool CanScratch => Inner.CanScratch;
    public long PositionSamples => Inner.PositionSamples;
    public long LengthSamples => Inner.LengthSamples;
    public double DurationSeconds => Inner.DurationSeconds;
    public IReadOnlyList<IDeckEffectInfo> Effects => Inner.Effects;

    public event Action? EffectsAttached
    {
        add => Inner.EffectsAttached += value;
        remove => Inner.EffectsAttached -= value;
    }

    public event Action? EndOfTrack
    {
        add => Inner.EndOfTrack += value;
        remove => Inner.EndOfTrack -= value;
    }

    public void LoadTrack(AudioSamples track) => Inner.LoadTrack(track);
    public IPreparedStems PrepareStems(StemSamples stems) => Inner.PrepareStems(stems);
    public void SwitchToStems(IPreparedStems prepared, StemSamples stems) => Inner.SwitchToStems(prepared, stems);
    public void Unload() => Inner.Unload();
    public void Play() => Inner.Play();
    public void Pause() => Inner.Pause();
    public void Seek(TimeSpan position) => Inner.Seek(position);
    public void SetSpeed(float speed) => Inner.SetSpeed(speed);
    public void SetKeyLock(bool on) => Inner.SetKeyLock(on);
    public void SetLoop(LoopRegion? loop) => Inner.SetLoop(loop);
    public void SetStemGain(int stem, float gain) => Inner.SetStemGain(stem, gain);
    public void SetMasterGain(float gain) => Inner.SetMasterGain(gain);
    public void SetCue(bool on) => Inner.SetCue(on);
    public float TakePostFaderPeak() => Inner.TakePostFaderPeak();
    public void SetEffectParam(string effectId, int paramId, double value) => Inner.SetEffectParam(effectId, paramId, value);
    public void SetEffectTempo(double bpm, bool includeEcho) => Inner.SetEffectTempo(bpm, includeEcho);
    public void SetTempoSpeed(float speed) => Inner.SetTempoSpeed(speed);
    public void SetGrid(double? anchorSec, double beatPeriodSec) => Inner.SetGrid(anchorSec, beatPeriodSec);
    public void ResetEffect(string? effectId) => Inner.ResetEffect(effectId);
    public void Dispose() => Inner.Dispose();
}
