namespace Sholto.App.Audio.Timing;

/// <summary>An <see cref="IAudioTimingSource"/> with no audio device behind it, for the headless hosts.</summary>
public sealed class NullAudioTimingSource : IAudioTimingSource
{
    public AudioTimingSummary? Read() => null;
}
