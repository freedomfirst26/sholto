using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Output;

public interface IStemWavWriter
{
    /// <summary>Writes drums, bass, other and vocals to <paramref name="directory"/>, named by <paramref name="fileNameTemplate"/>
    /// (<c>{stem}</c> and <c>{ext}</c> are replaced), and their <see cref="StemSetManifest"/>. A set already there is replaced only
    /// once all of the new one is on disk. Returns the four paths.</summary>
    /// <param name="decoder">How the separated track was decoded, for the manifest.</param>
    IReadOnlyList<string> Write(SeparatedStems stems, string directory, string fileNameTemplate, string decoder);
}
