namespace Sholto.App.Analysis.Stems;

/// <summary>Reads and writes the manifest beside a set of stem files.</summary>
public interface IStemManifestFile
{
    /// <summary>The set's manifest, or null when the set cannot be trusted: it has none, it is a layout this build does not know, it
    /// lacks a stem's divisor, or a stem file is missing or not the length it says.</summary>
    StemSetManifest? Read(StemPaths stems);

    /// <summary>Writes <paramref name="manifest"/> beside the stems.</summary>
    void Write(StemPaths stems, StemSetManifest manifest);
}
