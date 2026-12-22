using Sholto.App.Audio.Timing;


namespace Sholto.Host;

/// <summary>Builds the audio-timing options.</summary>
public interface IAudioTimingOptionsFactory
{
    AudioTimingOptions Create();
}
