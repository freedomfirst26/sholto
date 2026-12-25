### 9.2 Frozen before wave 1: the C# seam

As built by W1-A, in `src/Sholto.App.Audio/Playback/`. Frozen once W1-A merges; changes go through the integrator.

```csharp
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

/// <summary>A track's stems made ready to play, not yet on the deck (see <see cref="IDeckPlayback.PrepareStems"/>).</summary>
public interface IPreparedStems : IDisposable
{
    void SetSpeed(float speed);
    void SetKeyLock(bool on);
    void SetGain(int stem, float gain);
}

/// <summary>A deck playback that can play a file straight off disk (Bench; only the SoundFlow backend).</summary>
public interface IStreamingDeckPlayback : IDeckPlayback
{
    /// <summary>Puts <paramref name="filePath"/> on the deck, streaming; returns its length in frames (0 when unknown).</summary>
    long LoadStreaming(string filePath);
}

/// <summary>Builds each deck's <see cref="IDeckPlayback"/>.</summary>
public interface IDeckPlaybackFactory
{
    IDeckPlayback Create(int deckIndex);
}

/// <summary>The open sound output, whichever engine is behind it.</summary>
public interface ILiveAudioEngine : IDisposable
{
    MasterRoute Start(string? masterSpeakerName);
    MasterRoute SwitchDevice(string masterSpeakerName);
    void Stop();
    bool IsRunning { get; }
    void SetMasterCue(bool on);
    void SetHeadphoneMix(HeadphoneMixGains gains);
}
```

What differs from the draft, and what another backend must match:

- `Seek` takes a `TimeSpan` (the draft had a sample index) and `DurationSeconds` is its upper bound. SoundFlow turns the time into a sample itself; the control code still does the same arithmetic as before, so a backend must reproduce that rounding (single-precision duration, time to interleaved sample on a frame boundary) to stay bit-identical.
- Stems are two steps: `PrepareStems` off the app thread, then `SwitchToStems(prepared, stems)` on it, with speed and Key lock set on the prepared mix before the handover.
- `IsReady`, `Effects`, `EffectsAttached`, `SetTempoSpeed` (the beat-gate needs the fader's speed, not a scratch's) and the `includeEcho` flag of `SetEffectTempo` are additions.
- `SetLoop(region)` builds the wrap crossfade itself, so it is rebuilt each time the same loop is put back after a scratch.
- `LoadStreaming` is on `IStreamingDeckPlayback`, which only the SoundFlow backend implements.
- `IDeckPorts` (and so `IDeckSession`) exposes `IDeckPlayback Playback` where it exposed the engine deck. `IEngineDeck` is still a public type, reached from a playback or deck through `SoundFlowDeckExtensions`.
- `IAudioEngineFactory` returns `ILiveAudioEngine` and takes `IDeckPlayback`s; the deck format is `SoundFlowDeckFormat`, given to `AudioEngineFactory`'s constructor.

After W1-A: `Deck`, `DeckMixer`, `TransportControl`, `DeckScratch`, `DeckLooping`, `StemControl` and `TrackLoading` talk to `IDeckPlayback` only. Today's SoundFlow code sits behind it as `SoundFlowDeckPlayback`. `IEngineDeck`, `IMixSource.Component` and `ITrackLoading.AttachEngine` have left the public ports.
