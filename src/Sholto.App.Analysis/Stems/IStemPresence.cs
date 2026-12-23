namespace Sholto.App.Analysis.Stems;

/// <summary>Pure filesystem queries about whether a track's stems are already cached.</summary>
public interface IStemPresence
{
    /// <summary>The track's stems, when a complete set with a valid manifest is on disk.</summary>
    StemPaths? TryGet(string filePath);

    /// <summary>The track's stems from before sets had a manifest, or null. Their level and timing are not to be trusted: only for
    /// when no new set can be made.</summary>
    StemPaths? TryGetOld(string filePath);
}
