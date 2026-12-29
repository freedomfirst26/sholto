using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Playback;

namespace Sholto.App.Audio.Tests;

/// <summary>A real playback, remembering what it was last asked for. A new track or new stems start as a new player
/// does: unit speed, Key lock off and no loop.</summary>
internal sealed class SpyDeckPlayback(IDeckPlayback inner) : IDeckPlayback
{
    private readonly IDeckPlayback _inner = inner;

    public float RequestedSpeed { get; private set; } = 1f;
    public bool KeyLockRequested { get; private set; }
    public LoopRegion? ActiveLoop { get; private set; }
    /// <summary>The last stems made ready, and the ones switched in.</summary>
    public SpyPreparedStems? Prepared { get; private set; }
    public SpyPreparedStems? SwitchedIn { get; private set; }

    public bool IsReady => _inner.IsReady;
    public bool IsLoaded => _inner.IsLoaded;
    public bool IsPlaying => _inner.IsPlaying;
    public bool HasStems => _inner.HasStems;
    public bool CanScratch => _inner.CanScratch;
    public long PositionSamples => _inner.PositionSamples;
    public long LengthSamples => _inner.LengthSamples;
    public double DurationSeconds => _inner.DurationSeconds;
    public IReadOnlyList<IDeckEffectInfo> Effects => _inner.Effects;

    public event Action? EffectsAttached
    {
        add => _inner.EffectsAttached += value;
        remove => _inner.EffectsAttached -= value;
    }

    public event Action? EndOfTrack
    {
        add => _inner.EndOfTrack += value;
        remove => _inner.EndOfTrack -= value;
    }

    public void LoadTrack(AudioSamples track)
    {
        StartOver();
        _inner.LoadTrack(track);
    }

    public IPreparedStems PrepareStems(StemSamples stems) => Prepared = new SpyPreparedStems(_inner.PrepareStems(stems));

    public void SwitchToStems(IPreparedStems prepared, StemSamples stems)
    {
        var mix = (SpyPreparedStems)prepared;
        SwitchedIn = mix;
        RequestedSpeed = mix.RequestedSpeed;
        KeyLockRequested = mix.KeyLockRequested;
        ActiveLoop = null;
        _inner.SwitchToStems(mix.Inner, stems);
    }

    public void Unload()
    {
        StartOver();
        _inner.Unload();
    }

    public void Play() => _inner.Play();
    public void Pause() => _inner.Pause();
    public void Seek(TimeSpan position) => _inner.Seek(position);

    public void SetSpeed(float speed)
    {
        RequestedSpeed = speed;
        _inner.SetSpeed(speed);
    }

    public void SetKeyLock(bool on)
    {
        KeyLockRequested = on;
        _inner.SetKeyLock(on);
    }

    public void SetLoop(LoopRegion? loop)
    {
        if (_inner.HasStems) ActiveLoop = loop;
        _inner.SetLoop(loop);
    }

    public void SetStemGain(int stem, float gain) => _inner.SetStemGain(stem, gain);
    public void SetMasterGain(float gain) => _inner.SetMasterGain(gain);
    public void SetCue(bool on) => _inner.SetCue(on);
    public float TakePostFaderPeak() => _inner.TakePostFaderPeak();
    public void SetEffectParam(string effectId, int paramId, double value) => _inner.SetEffectParam(effectId, paramId, value);
    public void SetEffectTempo(double bpm, bool includeEcho) => _inner.SetEffectTempo(bpm, includeEcho);
    public void SetTempoSpeed(float speed) => _inner.SetTempoSpeed(speed);
    public void SetGrid(double? anchorSec, double beatPeriodSec) => _inner.SetGrid(anchorSec, beatPeriodSec);
    public void ResetEffect(string? effectId) => _inner.ResetEffect(effectId);
    public void Dispose() => _inner.Dispose();

    private void StartOver()
    {
        RequestedSpeed = 1f;
        KeyLockRequested = false;
        ActiveLoop = null;
    }
}
