using Sholto.App.Audio.Stems;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>A loud track's stems, written by the worker and read by the deck, are the stems the model produced.</summary>
public sealed class StemLevelRoundTripTests(ITestOutputHelper output) : IDisposable
{
    private const int Seconds = 8;
    private readonly ITestOutputHelper _output = output;
    private readonly StemRoundTripRig _rig = new();
    private readonly LoudSong _song = new(Seconds);

    public void Dispose() => _rig.Dispose();

    [Fact]
    public async Task A_drums_stem_peaking_at_one_and_a_half_keeps_its_true_level()
    {
        _rig.Write(_song);
        var stems = await _rig.ReadAsync();

        // The same samples through the same decoder and resampler, but from a float file that never needed scaling down.
        var expected = _rig.Decoder.Decode(_rig.Encode(Interleave(0), LoudSong.Rate, "true-drums.wav", "-c:a", "pcm_f32le"));
        double gain = Dot(stems.Drums.Span, expected) / _rig.Energy(expected);
        _output.WriteLine($"drums level after write and read: x{gain:F4}");
        Assert.InRange(gain, 0.9999, 1.0001);

        double worst = 0;
        for (int i = 0; i < Math.Min(expected.Length, stems.Length); i++) worst = Math.Max(worst, Math.Abs(expected[i] - stems.Drums.Span[i]));
        Assert.True(worst < 1e-4, $"largest difference {worst}");
    }

    [Fact]
    public async Task Muting_the_drums_of_a_loud_track_leaves_at_most_minus_30_dB_of_them()
    {
        _rig.Write(_song);
        var mixture = _rig.Decoder.Decode(_rig.Encode(_song.Mixture, LoudSong.Rate, "track.wav", "-c:a", "pcm_f32le"));
        var drums = _rig.Decoder.Decode(_rig.Encode(Interleave(0), LoudSong.Rate, "true-drums.wav", "-c:a", "pcm_f32le"));
        var stems = await _rig.ReadAsync();
        _rig.Balancer().Balance(stems, mixture);

        var played = _rig.Play(stems, StemMixDataProvider.Drums);

        // How much of the true drums is still in what is played: the least-squares share of them.
        double left = 20 * Math.Log10(Math.Abs(Dot(played, drums) / _rig.Energy(drums.AsSpan(0, played.Length))) + 1e-12);
        _output.WriteLine($"drums still heard with the drums muted: {left:F1} dB");
        Assert.True(left <= -30, $"{left:F1} dB of the drums are still played");
    }

    [Fact]
    public async Task Every_stem_up_plays_a_loud_track_exactly()
    {
        _rig.Write(_song);
        var mixture = _rig.Decoder.Decode(_rig.Encode(_song.Mixture, LoudSong.Rate, "track.wav", "-c:a", "pcm_f32le"));
        var stems = await _rig.ReadAsync();
        _rig.Balancer().Balance(stems, mixture);

        var played = _rig.Play(stems, muted: null);
        double peak = 0;
        for (int i = 0; i < played.Length; i++) peak = Math.Max(peak, Math.Abs(played[i] - mixture[i]));
        double db = 20 * Math.Log10(peak + 1e-30);
        _output.WriteLine($"every stem up against the track: {db:F1} dBFS peak difference");
        Assert.True(db < -120, $"peak difference {db:F1} dBFS");
    }

    private float[] Interleave(int source)
    {
        var a = new float[_song.Stems.Length * 2];
        for (int i = 0; i < _song.Stems.Length; i++)
        {
            a[2 * i] = _song.Stems.Channels[source * 2][i];
            a[2 * i + 1] = _song.Stems.Channels[source * 2 + 1][i];
        }
        return a;
    }

    private double Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        double s = 0;
        for (int i = 0; i < Math.Min(a.Length, b.Length); i++) s += (double)a[i] * b[i];
        return s;
    }
}
