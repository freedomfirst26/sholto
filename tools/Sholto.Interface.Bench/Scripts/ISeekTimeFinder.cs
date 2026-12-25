namespace Sholto.Interface.Bench.Scripts;

/// <summary>A script names a seek by sample; <c>IDeckPlayback.Seek</c> takes a time. This finds the time that lands on the
/// sample.</summary>
public interface ISeekTimeFinder
{
    /// <param name="sample">Interleaved, even, at most <paramref name="lengthSamples"/> - 2.</param>
    /// <param name="durationSeconds">The player's own single-precision duration.</param>
    /// <param name="lengthSamples">Interleaved samples on the deck.</param>
    TimeSpan Find(long sample, float durationSeconds, long lengthSamples);
}
