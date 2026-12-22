using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;

namespace Sholto.App.Audio;

/// <summary>Builds the per-load playback data providers, so <see cref="TrackLoading"/>
/// constructs none itself. Concrete types are returned because TrackLoading holds
/// them in concrete-typed fields and calls their members directly.</summary>
public interface IPlaybackProviderFactory
{
    /// <summary>Whole-track stereo provider with varispeed/scratch support.</summary>
    ScratchDataProvider Scratch(float[] stereoSamples, int sampleRate);

    /// <summary>As <see cref="Scratch(float[], int)"/>, over decoded audio in a (pooled, possibly longer) buffer; plays only its
    /// valid samples. Borrows the buffer: the caller keeps its reference for as long as the provider plays.</summary>
    ScratchDataProvider Scratch(AudioSamples audio);

    /// <summary>Stem-mix provider over the separated stems.</summary>
    StemMixDataProvider Stems(StemSamples stemSamples, int sampleRate);
}
