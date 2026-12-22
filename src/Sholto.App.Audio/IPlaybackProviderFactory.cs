using Sholto.App.Analysis.Stems;

namespace Sholto.App.Audio;

/// <summary>Builds the per-load playback data providers, so <see cref="TrackLoading"/>
/// constructs none itself. Concrete types are returned because TrackLoading holds
/// them in concrete-typed fields and calls their members directly.</summary>
public interface IPlaybackProviderFactory
{
    /// <summary>Whole-track stereo provider with varispeed/scratch support.</summary>
    ScratchDataProvider CreateScratch(float[] stereoSamples, int sampleRate);

    /// <summary>A provider over the first <paramref name="length"/> samples of a (pooled, possibly longer) buffer.</summary>
    ScratchDataProvider CreateScratch(float[] stereoSamples, int length, int sampleRate);

    /// <summary>Stem-mix provider over the separated stems.</summary>
    StemMixDataProvider CreateStems(StemSamples stemSamples, int sampleRate);
}
