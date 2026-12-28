using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;

namespace Sholto.App.Audio.Playback;

/// <summary>The open sound output, whichever engine is behind it.</summary>
public interface ILiveAudioEngine : IDisposable
{
    MasterRoute Start(string? masterSpeakerName);
    MasterRoute SwitchDevice(string masterSpeakerName);
    void Stop();
    bool IsRunning { get; }
    /// <summary>No sound will come until a device is started again: not started, the engine faulted or the card went away.</summary>
    bool HasStopped { get; }
    void SetMasterCue(bool on);
    void SetHeadphoneMix(HeadphoneMixGains gains);
}
