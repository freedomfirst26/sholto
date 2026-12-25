### 9.2 Frozen before wave 1: the C# seam

Draft, to live in `src/Sholto.App.Audio/Playback/`. W1-A may refine names during its work; after W1-A merges it is frozen and changes go through the integrator.

```csharp
/// <summary>One deck's sound, as the deck's control code sees it. App thread.</summary>
public interface IDeckPlayback : IDisposable
{
    bool IsLoaded { get; }
    bool IsPlaying { get; }          // what was last asked for, answered at once
    bool HasStems { get; }
    bool CanScratch { get; }
    long PositionSamples { get; }    // a seek asked for but not yet applied is reported as the position
    long LengthSamples { get; }
    void LoadTrack(AudioSamples track);     // takes the caller's reference; released when no longer read
    void SwitchToStems(StemSamples stems);  // handover at the playhead; takes the caller's reference
    void Unload();
    void Play();
    void Pause();
    void Seek(long sample);
    void SetSpeed(float speed);
    void SetKeyLock(bool on);
    void SetLoop(LoopRegion? loop);         // the backend prepares the wrap crossfade itself
    void SetStemGain(int stem, float gain);
    void SetMasterGain(float gain);
    void SetCue(bool on);
    float TakePostFaderPeak();
    void SetEffectParam(string effectId, int paramId, double value);
    void SetEffectTempo(double bpm);
    void SetGrid(double? anchorSec, double beatPeriodSec);
    void ResetEffect(string? effectId);     // null: every effect
    event Action? EndOfTrack;               // raised on the app thread
}

public interface IDeckPlaybackFactory { IDeckPlayback Create(int deckIndex); }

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

After W1-A: `Deck`, `DeckMixer`, `TransportControl`, `DeckScratch`, `DeckLooping`, `StemControl` and `TrackLoading` talk to `IDeckPlayback` only. Today's SoundFlow code sits behind it as `SoundFlowDeckPlayback`. `IEngineDeck`, `IMixSource.Component` and `ITrackLoading.AttachEngine` leave the public ports and become internal to the SoundFlow side. `IAudioEngineFactory` returns `ILiveAudioEngine`.

