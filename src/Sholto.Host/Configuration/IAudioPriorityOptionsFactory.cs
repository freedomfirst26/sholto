using Sholto.App.Audio.Scheduling;

namespace Sholto.Host.Configuration;

/// <summary>Builds the audio-priority options.</summary>
public interface IAudioPriorityOptionsFactory
{
    AudioPriorityOptions Create();
}
