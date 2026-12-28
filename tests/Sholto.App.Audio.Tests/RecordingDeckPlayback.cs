using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Tests;

/// <summary>A deck's sound with nothing behind it: remembers what it was asked. Given <paramref name="stems"/>, loops and
/// stem gains also reach that real provider, as the SoundFlow playback would send them.</summary>
internal sealed class RecordingDeckPlayback(Func<StemMixDataProvider?>? stems = null) : IDeckPlayback
{
    private readonly Func<StemMixDataProvider?>? _stems = stems;
    private AudioSamples? _track;
    private StemSamples? _heldStems;

    public List<string> Calls { get; } = [];

    public bool IsReady => true;
    public bool IsLoaded { get; private set; }
    public bool IsPlaying { get; private set; }
    public bool HasStems => _stems?.Invoke() is not null || _heldStems is not null;
    public bool CanScratch => IsLoaded;
    public long PositionSamples { get; set; }
    public long LengthSamples { get; private set; }
    public double DurationSeconds => LengthSamples / 2.0 / 48000;
    public IReadOnlyList<IDeckEffectInfo> Effects => [];

    public event Action? EffectsAttached { add { } remove { } }
    public event Action? EndOfTrack { add { } remove { } }

    public void LoadTrack(AudioSamples track)
    {
        _track = track;
        IsLoaded = true;
        LengthSamples = track.Frames * 2;
        Calls.Add("load");
    }

    public IPreparedStems PrepareStems(StemSamples stems) => new RecordingPreparedStems(Calls);

    public void SwitchToStems(IPreparedStems prepared, StemSamples stems)
    {
        _heldStems = stems;
        Calls.Add("switchToStems");
    }

    public void Unload()
    {
        _track?.Samples.Release();
        _track = null;
        _heldStems?.Release();
        _heldStems = null;
        IsLoaded = false;
        IsPlaying = false;
        LengthSamples = 0;
        Calls.Add("unload");
    }

    public void Play()
    {
        IsPlaying = true;
        Calls.Add("play");
    }

    public void Pause()
    {
        IsPlaying = false;
        Calls.Add("pause");
    }

    public void Seek(TimeSpan position) => Calls.Add(FormattableString.Invariant($"seek {position.TotalSeconds:0.###}"));
    public void SetSpeed(float speed) => Calls.Add(FormattableString.Invariant($"speed {speed:0.###}"));
    public void SetKeyLock(bool on) => Calls.Add($"keyLock {on}");

    public void SetLoop(LoopRegion? loop)
    {
        Calls.Add(loop is { } r ? $"loop {r.StartSample} {r.EndSample}" : "loop off");
        if (_stems?.Invoke() is not { } provider) return;
        if (loop is { } region) provider.BuildLoopTail(region.EndSample);
        provider.SetLoop(loop);
    }

    public void SetStemGain(int stem, float gain) => _stems?.Invoke()?.SetGain(stem, gain);
    public void SetMasterGain(float gain) { }
    public void SetCue(bool on) { }
    public float TakePostFaderPeak() => 0f;
    public void SetEffectParam(string effectId, int paramId, double value) { }
    public void SetEffectTempo(double bpm, bool includeEcho) { }
    public void SetTempoSpeed(float speed) { }
    public void SetGrid(double? anchorSec, double beatPeriodSec) { }
    public void ResetEffect(string? effectId) { }
    public void Dispose() => Unload();
}
