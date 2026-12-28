namespace Sholto.App.Audio.Native;

/// <summary>
/// The sample SoundFlow 1.4.2's <c>SoundPlayer.Seek(TimeSpan)</c> lands on, step for step as its IL does it, so that
/// cues, loops and jumps fall on the same sample in both engines. All in single precision:
/// duration = length / 2 / rate; time = (float)seconds clamped to [0, duration];
/// index = (int)(time / duration * length); then down to a frame boundary and clamped to [0, length - 2].
/// </summary>
internal sealed class SoundFlowSeekRounding
{
    private const int Channels = 2;

    /// <summary><c>SoundPlayer.Duration</c>, in seconds, of <paramref name="lengthSamples"/> interleaved samples.</summary>
    public float Duration(long lengthSamples, int sampleRate) =>
        lengthSamples <= 0 ? 0f : (float)((float)((float)(int)lengthSamples / (float)Channels) / (float)sampleRate);

    /// <summary>The interleaved sample a seek to <paramref name="position"/> goes to.</summary>
    public long Sample(TimeSpan position, long lengthSamples, int sampleRate)
    {
        int length = (int)lengthSamples;
        float duration = Duration(length, sampleRate);
        if (duration <= 0f) return 0;
        float time = Math.Max(0f, Math.Clamp((float)position.TotalSeconds, 0f, duration));
        int index = (int)(float)((float)(time / duration) * (float)length);
        return Math.Clamp(index / Channels * Channels, 0, Math.Max(0, length - Channels));
    }
}
