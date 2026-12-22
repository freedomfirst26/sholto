using Sholto.App.Analysis.Pooling;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Sholto.App.Audio;

/// <summary>Shared tail for the NAudio-based strategies (MP3, WAV/AIFF): downmix
/// mono→stereo, resample to <see cref="AudioFileDecoder.TargetSampleRate"/>, and read
/// the whole stream into one float array. TotalTime is only an estimate on VBR sources,
/// so the buffer is padded and grown if the decoder overruns, then trimmed.</summary>
public sealed class NAudioDecoding : INAudioDecoding
{
    // Samples asked of NAudio per Read. NAudio's sample converters size a scratch byte array to the request, so asking for
    // the whole track at once made every decode allocate (and the GC collect) a second track-sized array.
    private const int ReadBlockSamples = 1 << 16;

    public float[] ReadNAudioToFloats(WaveStream waveStream)
    {
        using (waveStream)
        {
            ISampleProvider provider = waveStream is ISampleProvider sp
                ? sp
                : waveStream.ToSampleProvider();

            if (provider.WaveFormat.Channels == 1)
                provider = new MonoToStereoSampleProvider(provider);

            if (provider.WaveFormat.SampleRate != AudioFileDecoder.TargetSampleRate)
                provider = new WdlResamplingSampleProvider(provider, AudioFileDecoder.TargetSampleRate);

            long estimatedSamples = (long)(waveStream.TotalTime.TotalSeconds * AudioFileDecoder.TargetSampleRate * AudioFileDecoder.TargetChannels)
                                    + AudioFileDecoder.TargetSampleRate * AudioFileDecoder.TargetChannels; // +1 sec pad
            var samples = new float[estimatedSamples];
            int filled = 0;
            int read;
            while ((read = provider.Read(samples, filled, Math.Min(ReadBlockSamples, samples.Length - filled))) > 0)
            {
                filled += read;
                if (filled == samples.Length)
                    Array.Resize(ref samples, samples.Length + samples.Length / 2);
            }

            if (filled != samples.Length) Array.Resize(ref samples, filled);
            return samples;
        }
    }

    /// <summary>Decodes into a pooled buffer: the estimate (length + 1 s) is rented up front, so the usual case fills it once and
    /// just sets the length, with no trim copy; a stream longer than its estimate moves to a bigger rented buffer.</summary>
    public PooledBuffer<float> ReadNAudioInto(WaveStream waveStream, IBufferPool<float> pool)
    {
        using (waveStream)
        {
            ISampleProvider provider = waveStream is ISampleProvider sp
                ? sp
                : waveStream.ToSampleProvider();

            if (provider.WaveFormat.Channels == 1)
                provider = new MonoToStereoSampleProvider(provider);

            if (provider.WaveFormat.SampleRate != AudioFileDecoder.TargetSampleRate)
                provider = new WdlResamplingSampleProvider(provider, AudioFileDecoder.TargetSampleRate);

            long estimated = (long)(waveStream.TotalTime.TotalSeconds * AudioFileDecoder.TargetSampleRate * AudioFileDecoder.TargetChannels)
                             + AudioFileDecoder.TargetSampleRate * AudioFileDecoder.TargetChannels; // +1 sec pad
            var buffer = pool.Rent((int)Math.Min(estimated, Array.MaxLength));
            try
            {
                int filled = 0;
                int read;
                while ((read = provider.Read(buffer.Segment.Array!, filled, Math.Min(ReadBlockSamples, buffer.Length - filled))) > 0)
                {
                    filled += read;
                    if (filled < buffer.Length) continue;
                    var bigger = pool.Rent(buffer.Length + buffer.Length / 2);
                    buffer.Span.CopyTo(bigger.Span); // full: filled == Length here
                    buffer.Release();
                    buffer = bigger;
                }
                buffer.SetLength(filled);
                return buffer;
            }
            catch
            {
                buffer.Release();
                throw;
            }
        }
    }
}
