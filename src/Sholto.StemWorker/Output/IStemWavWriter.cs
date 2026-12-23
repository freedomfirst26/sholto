using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Output;

public interface IStemWavWriter
{
    /// <summary>Writes drums, bass, other and vocals to <paramref name="directory"/>, named by <paramref name="fileNameTemplate"/>
    /// (<c>{stem}</c> and <c>{ext}</c> are replaced), and the <see cref="StemSetManifest"/> beside them. An older set in the same
    /// place is replaced only once every new file is complete. Returns the four stem paths.</summary>
    IReadOnlyList<string> Write(SeparatedStems stems, string directory, string fileNameTemplate);
}
