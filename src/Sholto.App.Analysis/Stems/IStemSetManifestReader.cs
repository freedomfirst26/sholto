namespace Sholto.App.Analysis.Stems;

public interface IStemSetManifestReader
{
    /// <summary>The manifest of the stems at <paramref name="paths"/>, or null when the set cannot be trusted: no manifest (an older
    /// set), one that is damaged or of another version, or stem files shorter than it says.</summary>
    StemSetManifest? TryRead(StemPaths paths);
}
