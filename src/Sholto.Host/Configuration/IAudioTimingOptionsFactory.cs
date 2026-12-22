using Sholto.App.Audio.Timing;


namespace Sholto.Host.Configuration;

/// <summary>Builds the audio-timing options.</summary>
public interface IAudioTimingOptionsFactory
{
    AudioTimingOptions Create();
}
