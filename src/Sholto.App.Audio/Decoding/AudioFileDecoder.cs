using Sholto.App.Analysis;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.Data;

namespace Sholto.App.Audio.Decoding;

/// <summary>
/// Decodes an audio file into interleaved float PCM at <see cref="TargetSampleRate"/> /
/// <see cref="TargetChannels"/> — the format both analysis and playback consume.
///
/// Decoding is delegated to a per-format <see cref="IAudioDecodeStrategy"/>. ffmpeg is
/// preferred for every format it reads (its resampler keeps the top octave of 44.1 kHz
/// files); in-process decoders back it up when ffmpeg is missing or fails: MP3 via NLayer
/// (NAudio's own MP3 path uses MediaFoundation, which is absent on Linux), WAV/AIFF via
/// NAudio's managed readers, FLAC via SoundFlow/miniaudio. M4A/AAC is ffmpeg only. The
/// lineup is <see cref="AudioDecoderFactory"/>. Each strategy normalises to the same 48 kHz
/// stereo float array.
///
/// The strategy list (and, via <see cref="FlacDecodeStrategy"/>, the SoundFlow engine
/// handle) is supplied by the caller — composed once at the top in App.axaml.cs — rather
/// than reached through a global.
/// </summary>
public sealed class AudioFileDecoder(IAudioDecodeStrategy[] strategies) : IAudioFileDecoder
{
    // Match AudioEngine output rate so SoundFlow doesn't have to resample on
    // playback — a rate mismatch here makes the audio play at engineRate/sourceRate
    // speed (e.g. 48000/44100 = 8.8% too fast).
    public const int TargetSampleRate = EngineAudio.SampleRate;
    public const int TargetChannels = 2;

    private readonly IAudioDecodeStrategy[] _strategies = strategies;

    public float[] Decode(string filePath) => StrategyFor(filePath).Decode(filePath);

    public AudioSamples DecodeInto(string filePath, IBufferPool<float> pool) =>
        new(StrategyFor(filePath).DecodeInto(filePath, pool), TargetSampleRate, TargetChannels);

    private IAudioDecodeStrategy StrategyFor(string filePath)
    {
        string ext = Path.GetExtension(filePath).ToLowerInvariant();
        return Array.Find(_strategies, s => s.CanDecode(ext))
            ?? throw new NotSupportedException($"No decode strategy for '{ext}' ({filePath}).");
    }
}
