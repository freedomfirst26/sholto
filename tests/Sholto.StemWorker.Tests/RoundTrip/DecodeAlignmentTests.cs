using Sholto.StemWorker.Input;
using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>The worker decodes a track to 44.1 kHz and the deck decodes it to 48 kHz. What the worker read, written as a stem and
/// read back by the deck, must be the deck's own decode of the file, sample for sample: 25 ms of MP3 decoder delay counted by one
/// and not the other turned the stem subtraction into an echo of the whole song.</summary>
public sealed class DecodeAlignmentTests(ITestOutputHelper output) : IDisposable
{
    private readonly ITestOutputHelper _output = output;
    private readonly StemRoundTripRig _rig = new();

    public void Dispose() => _rig.Dispose();

    [Theory]
    [InlineData("lame-header.mp3", 44100, "-b:a 320k")]
    [InlineData("no-header.mp3", 44100, "-b:a 320k -write_xing 0 -id3v2_version 0")]
    [InlineData("vbr.mp3", 44100, "-q:a 2")]
    [InlineData("48k.mp3", 48000, "-b:a 320k")]
    [InlineData("48k-no-header.mp3", 48000, "-b:a 320k -write_xing 0 -id3v2_version 0")]
    [InlineData("a.m4a", 44100, "-b:a 256k")]
    [InlineData("48k.m4a", 48000, "-b:a 256k")]
    [InlineData("a.flac", 44100, "")]
    [InlineData("48k.flac", 48000, "")]
    [InlineData("a.wav", 44100, "-c:a pcm_s16le")]
    [InlineData("48k.wav", 48000, "-c:a pcm_s16le")]
    public async Task The_separator_and_the_deck_start_a_track_at_the_same_sample(string name, int rate, string codec)
    {
        // Tones below 15 kHz with a random start each: no two shifts of it look alike, and no codec or resampler drops any of it.
        var random = new Random(9);
        const int seconds = 4;
        var source = new float[rate * seconds * 2];
        for (int k = 0; k < 60; k++)
        {
            double hz = 80 * Math.Pow(150, random.NextDouble()), phase = random.NextDouble() * 6.28, beat = 0.5 + random.NextDouble() * 4;
            for (int i = 0; i < source.Length; i++)
                source[i] += (float)(0.012 * Math.Sin(2 * Math.PI * hz * (i / 2) / rate + phase + i % 2) * (1 + Math.Sin(2 * Math.PI * beat * (i / 2) / rate + phase)) / 2);
        }
        var file = _rig.Encode(source, rate, name, codec.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        var read = new FfmpegAudioInputReader(new StemWorkerOptions()).Read(file, CancellationToken.None);
        var silence = new float[read.Length];
        _rig.Write(new SeparatedStems([read.Left, read.Right, silence, silence, silence, silence, silence, silence], read.Length));
        var stem = (await _rig.ReadStems()).Drums;
        var deck = _rig.DeckDecode(file);

        double error = 0, energy = 0;
        int samples = Math.Min(stem.Length, deck.Length);
        for (int i = 9600; i < samples - 9600; i++)
        {
            double d = stem.Span[i] - deck[i];
            error += d * d;
            energy += (double)deck[i] * deck[i];
        }
        double db = 10 * Math.Log10(error / energy);
        _output.WriteLine($"{name}: {db:F1} dB apart, {stem.Length / 2} and {deck.Length / 2} frames");
        Assert.InRange(stem.Length - deck.Length, -4, 4);
        // One sample of shift would already leave about -20 dB here; 16-bit rounding leaves about -65.
        Assert.True(db < -55, $"{db:F1} dB apart");
    }
}
