namespace Sholto.App.Audio;

/// <summary>
/// The one decoder lineup: which strategy decodes which extension, and in what order.
/// Built once at the composition root.
///
/// <para>ffmpeg comes first for every format it reads, with an in-process decoder as the
/// fallback when ffmpeg is missing or rejects the file: NLayer for MP3, NAudio for WAV/AIFF,
/// miniaudio for FLAC. ffmpeg's resampler (swr) keeps the top octave of a 44.1 kHz file
/// where NAudio's WDL resampler loses ~8 dB at 16 kHz and lands one frame late. That matters
/// most for stems: the stem worker writes 44.1 kHz WAVs, so every stem goes through this
/// path. M4A/AAC has no in-process decoder on Linux, so ffmpeg is its only strategy.</para>
/// </summary>
public sealed class AudioDecoderFactory
{
    /// <summary>The lineup over the given strategies, ffmpeg preferred.</summary>
    public AudioFileDecoder Create(IAudioDecodeStrategy ffmpeg, IAudioDecodeStrategy flac, INAudioDecoding naudio) =>
        new(
        [
            // MP3: ffmpeg also decodes a 3:45 file in ~0.6 s vs NLayer's ~2.2 s.
            new FallbackDecodeStrategy(ffmpeg, new Mp3DecodeStrategy(naudio)),
            new FallbackDecodeStrategy(ffmpeg, new WavDecodeStrategy(naudio)),
            new FallbackDecodeStrategy(ffmpeg, flac),
            ffmpeg,
        ]);
}
