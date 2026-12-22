using Sholto.App.Audio.Output;


namespace Sholto.Host.Configuration;

/// <summary>Builds the audio-output options.</summary>
public interface IAudioOutputOptionsFactory
{
    AudioOutputOptions Create();
}
