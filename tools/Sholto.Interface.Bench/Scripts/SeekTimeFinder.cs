namespace Sholto.Interface.Bench.Scripts;

/// <inheritdoc cref="ISeekTimeFinder"/>
/// <remarks>SoundFlow 1.4.2 turns the time into a sample in single precision, truncating:
/// <c>(int)((float)seconds / duration * (float)length)</c>, then rounds down to a frame. A time computed naively can land
/// one frame early, so candidates around the frame are tried against that same arithmetic.</remarks>
public sealed class SeekTimeFinder : ISeekTimeFinder
{
    private const int SampleRate = 48000;
    // Ticks of 100 ns either side of the frame: several frames' worth.
    private const long SearchTicks = 2000;

    public TimeSpan Find(long sample, float durationSeconds, long lengthSamples)
    {
        long middle = (long)Math.Round((sample / 2 + 0.5) * TimeSpan.TicksPerSecond / SampleRate);
        for (long step = 0; step <= SearchTicks; step++)
        {
            if (Lands(middle + step, sample, durationSeconds, lengthSamples)) return TimeSpan.FromTicks(middle + step);
            if (middle >= step && Lands(middle - step, sample, durationSeconds, lengthSamples)) return TimeSpan.FromTicks(middle - step);
        }
        throw new InvalidOperationException($"no seek time lands on sample {sample} of {lengthSamples}");
    }

    private bool Lands(long ticks, long sample, float durationSeconds, long lengthSamples)
    {
        float seconds = Math.Clamp((float)TimeSpan.FromTicks(ticks).TotalSeconds, 0f, durationSeconds);
        float scaled = seconds / durationSeconds * (float)lengthSamples;
        return (int)scaled / 2 * 2 == sample;
    }
}
