using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;

namespace Sholto.App.Audio.Playback;

/// <summary>One deck's sound, as the deck's control code sees it. App thread, except <see cref="PrepareStems"/>.</summary>
public interface IDeckPlayback : IDisposable
{
    /// <summary>The output has been attached: a track can be loaded.</summary>
    bool IsReady { get; }
    bool IsLoaded { get; }
    /// <summary>What was last asked for, answered at once.</summary>
    bool IsPlaying { get; }
    bool HasStems { get; }
    bool CanScratch { get; }
    /// <summary>Interleaved stereo samples. A seek asked for but not yet applied is reported as the position.</summary>
    long PositionSamples { get; }
    long LengthSamples { get; }
    /// <summary>The loaded track's length as the player counts it (single precision); the upper bound of a seek. 0 with no track.</summary>
    double DurationSeconds { get; }

    /// <summary>Takes the caller's reference; released when no longer read. Speed and Key lock are asked for afterwards.</summary>
    void LoadTrack(AudioSamples track);

    /// <summary>Builds what plays <paramref name="stems"/>. Heavy: call it off the app thread. The caller sets speed, Key lock
    /// and stem gains on the result, then hands it to <see cref="SwitchToStems"/>, or disposes it.</summary>
    IPreparedStems PrepareStems(StemSamples stems);

    /// <summary>Handover at the playhead. Takes <paramref name="prepared"/> (from this playback's <see cref="PrepareStems"/>)
    /// and the caller's reference to <paramref name="stems"/>; both are dropped if the output is not attached.</summary>
    void SwitchToStems(IPreparedStems prepared, StemSamples stems);

    void Unload();
    void Play();
    void Pause();
    void Seek(TimeSpan position);
    void SetSpeed(float speed);
    void SetKeyLock(bool on);
    /// <summary>The backend prepares the wrap crossfade itself.</summary>
    void SetLoop(LoopRegion? loop);
    void SetStemGain(int stem, float gain);
    void SetMasterGain(float gain);
    void SetCue(bool on);
    float TakePostFaderPeak();

    /// <summary>The effects in the deck's chain; empty until the chain exists.</summary>
    IReadOnlyList<IDeckEffectInfo> Effects { get; }
    /// <summary>The chain now exists (<see cref="Effects"/> is filled): settings sent before this were dropped.</summary>
    event Action? EffectsAttached;
    void SetEffectParam(string effectId, int paramId, double value);
    /// <summary>The tempo for every tempo-synced effect; the echo takes it only with <paramref name="includeEcho"/>.</summary>
    void SetEffectTempo(double bpm, bool includeEcho);
    /// <summary>The tempo fader's speed (never a scratch's), for effects locked to the grid.</summary>
    void SetTempoSpeed(float speed);
    void SetGrid(double? anchorSec, double beatPeriodSec);
    /// <param name="effectId">Null: every effect.</param>
    void ResetEffect(string? effectId);

    /// <summary>Raised on the app thread. Nothing listens yet, and the SoundFlow backend does not raise it.</summary>
    event Action? EndOfTrack;
}
