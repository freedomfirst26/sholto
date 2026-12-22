using Sholto.App.Audio;

namespace Sholto.Host.Configuration;

/// <summary>Builds the audio-timing options.</summary>
public interface IAudioTimingOptionsFactory
{
    AudioTimingOptions Create();
}
