namespace Sholto.App.Analysis.Stems;

/// <summary>
/// Port: decodes the four separated stem WAVs into sample buffers. Implemented in
/// <c>Sholto.App.Audio</c>, which this project may not reference.
/// </summary>
public interface IStemDecoder
{
    /// <summary>The stems as the model produced them: each file's samples times its divisor in the set's manifest. A set without a
    /// manifest is returned as it is in the files, with <see cref="StemSamples.AtTrueLevel"/> false. When <paramref name="progress"/>
    /// is not null it is called with the fraction of the four stems decoded so far (0..1), always ending at 1.</summary>
    Task<StemSamples> DecodeAsync(StemPaths paths, CancellationToken ct = default, Action<double>? progress = null);
}
