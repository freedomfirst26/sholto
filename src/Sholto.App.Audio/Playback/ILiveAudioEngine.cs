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
    void SetMasterCue(bool on);
    void SetHeadphoneMix(HeadphoneMixGains gains);
}
