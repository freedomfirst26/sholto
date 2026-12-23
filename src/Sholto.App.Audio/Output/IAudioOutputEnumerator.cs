namespace Sholto.App.Audio.Output;

public interface IAudioOutputEnumerator
{
    IReadOnlyList<AudioDevice> EnumerateOutputs();
}
