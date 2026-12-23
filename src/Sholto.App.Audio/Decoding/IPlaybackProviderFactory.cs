using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Decoding;

/// <summary>Builds the per-load playback data providers, so <see cref="TrackLoading"/>
/// constructs none itself. Concrete types are returned because TrackLoading holds
/// them in concrete-typed fields and calls their members directly.</summary>
public interface IPlaybackProviderFactory
{
    /// <summary>Whole-track stereo provider with varispeed/scratch support.</summary>
    ScratchDataProvider CreateScratch(float[] stereoSamples, int sampleRate);

    /// <summary>As <see cref="CreateScratch(float[], int)"/>, over decoded audio in a (pooled, possibly longer) buffer; plays only
    /// its valid samples. Borrows the buffer: the caller keeps its reference for as long as the provider plays.</summary>
    ScratchDataProvider CreateScratch(AudioSamples audio);

    /// <summary>Stem-mix provider over the separated stems.</summary>
    StemMixDataProvider CreateStems(StemSamples stemSamples, int sampleRate);
}
