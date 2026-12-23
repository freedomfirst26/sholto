using Sholto.App.Audio.Decoding;
using Sholto.StemWorker.Input;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>The separator decodes the track at 44.1 kHz and the deck at 48 kHz, in two processes. The stems only line up with the
/// track if both start on the same sample, whatever decoder delay the format has.</summary>
public sealed class DecodeAlignmentTests(ITestOutputHelper output) : IDisposable
{
    private const int Seconds = 6;
    private const int MaxLag = 2400;
    private readonly ITestOutputHelper _output = output;
    private readonly StemRoundTripRig _rig = new();

    public void Dispose() => _rig.Dispose();

    public static TheoryData<string, int, string[]> Formats => new()
    {
        { "lame-header.mp3", 44100, ["-c:a", "libmp3lame", "-b:a", "320k"] },
        { "no-header.mp3", 44100, ["-c:a", "libmp3lame", "-b:a", "320k", "-write_xing", "0"] },
        { "track.m4a", 44100, ["-c:a", "aac", "-b:a", "256k"] },
        { "track.flac", 44100, ["-c:a", "flac"] },
        { "track.wav", 44100, ["-c:a", "pcm_s16le"] },
        { "lame-header-48k.mp3", 48000, ["-c:a", "libmp3lame", "-b:a", "320k"] },
        { "no-header-48k.mp3", 48000, ["-c:a", "libmp3lame", "-b:a", "320k", "-write_xing", "0"] },
        { "track-48k.m4a", 48000, ["-c:a", "aac", "-b:a", "256k"] },
        { "track-48k.flac", 48000, ["-c:a", "flac"] },
        { "track-48k.wav", 48000, ["-c:a", "pcm_s16le"] },
    };

    [Theory]
    [MemberData(nameof(Formats))]
    public void The_separator_and_the_deck_decode_a_file_to_the_same_samples(string name, int rate, string[] codec)
    {
        var path = _rig.Encode(Music(rate), rate, name, codec);

        var deck = _rig.Decoder.Decode(path);
        var input = new FfmpegAudioInputReader(new StemWorkerOptions()).Read(path, CancellationToken.None);
        // The separator's input as a stem file would hold it, read back the way a deck reads a stem.
        var asStem = new float[input.Length * 2];
        for (int i = 0; i < input.Length; i++) { asStem[2 * i] = input.Left[i]; asStem[2 * i + 1] = input.Right[i]; }
        var stem = _rig.Decoder.Decode(_rig.Encode(asStem, 44100, name + "-stem.wav", "-c:a", "pcm_f32le"));

        Assert.InRange(stem.Length - deck.Length, -4, 4);
        int lag = Enumerable.Range(-MaxLag, 2 * MaxLag + 1).MaxBy(l => Correlation(deck, stem, l));
        // The first and last tenth of a second hold the resampler's edges.
        int from = AudioFileDecoder.TargetSampleRate / 5, to = Math.Min(deck.Length, stem.Length) - from;
        double error = 0, energy = 0;
        for (int i = from; i < to; i++) { error += Math.Pow(deck[i] - stem[i], 2); energy += Math.Pow(deck[i], 2); }
        double db = 10 * Math.Log10(error / energy + 1e-30);
        _output.WriteLine($"{name}: lag {lag} samples, difference {db:F1} dB");
        Assert.Equal(0, lag);
        Assert.True(db < -60, $"difference {db:F1} dB");
    }

    // Half a second from the middle of the left channel.
    private double Correlation(float[] deck, float[] stem, int lag)
    {
        int start = deck.Length / 4;
        double s = 0;
        for (int i = 0; i < 24000; i++) s += (double)deck[2 * (start + i)] * stem[2 * (start + i + lag)];
        return s;
    }

    // Partials at random pitches below 9 kHz, so every codec and both sample rates keep all of it, different in the two channels.
    // They share no common period, so the correlation has one peak.
    private float[] Music(int rate)
    {
        const int partials = 24;
        var rng = new Random(9);
        var a = new float[rate * Seconds * 2];
        for (int p = 0; p < partials; p++)
        {
            double step = 2 * Math.PI * (60 + rng.NextDouble() * 8900) / rate, phase = rng.NextDouble() * 6;
            int channel = p % 2;
            for (int i = 0; i < rate * Seconds; i++) a[2 * i + channel] += (float)(0.06 * Math.Sin(phase + step * i));
        }
        return a;
    }
}
