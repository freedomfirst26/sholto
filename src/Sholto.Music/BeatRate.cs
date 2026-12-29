namespace Sholto.Music;

/// <summary>Beats to seconds and back at a steady tempo. The caller picks which BPM it means (the song's own, or as it
/// plays now) and checks that it is above 0: without a tempo <see cref="SecondsFor"/> has no finite answer.</summary>
/// <param name="Bpm">Beats per minute.</param>
public readonly record struct BeatRate(double Bpm)
{
    private const double SecondsPerMinute = 60.0;

    /// <summary>How long <paramref name="beats"/> beats last, in seconds.</summary>
    public double SecondsFor(double beats) => beats * SecondsPerMinute / Bpm;

    /// <summary>How many beats fit in <paramref name="seconds"/>.</summary>
    public double BeatsIn(double seconds) => seconds * Bpm / SecondsPerMinute;
}
