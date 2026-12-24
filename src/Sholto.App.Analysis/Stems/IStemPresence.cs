namespace Sholto.App.Analysis.Stems;

/// <summary>Pure filesystem queries about whether a track's stems are already cached.</summary>
public interface IStemPresence
{
    /// <summary>The track's stems, if they are all there with a manifest saying how to read them.</summary>
    StemPaths? TryGet(string filePath);

    /// <summary>The track's stems from before sets had a manifest, or null when it has none or has a set <see cref="TryGet"/> returns.
    /// Their levels and timing cannot be trusted, so the track is to be separated again; they are only for when that is impossible.</summary>
    StemPaths? TryGetOld(string filePath);
}
