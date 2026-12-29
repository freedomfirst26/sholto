using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Stems;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.StemMixture;

public class StemMixtureBalancerTests
{
    // The drums' place among a deck's four stems.
    private const int Drums = 0;

    private static float[] Noise(Random rng, int n, float scale)
    {
        var a = new float[n];
        for (int i = 0; i < n; i++) a[i] = (float)(rng.NextDouble() * 2 - 1) * scale;
        return a;
    }

    private static float[] Play(StemSamples stems, int samples, Action<IPreparedStems>? prepare = null)
    {
        using var deck = new OfflineStems().Load(stems, prepare);
        return deck.Play(samples);
    }

    [Fact]
    public void Unity_sum_plays_the_mixture()
    {
        var rng = new Random(7);
        const int n = 2 * 48000;
        var mixture = Noise(rng, n, 0.9f);
        // Stems that do not sum to the mixture: the model's error.
        var stems = new StemSamples(Noise(rng, n, 0.3f), Noise(rng, n, 0.3f), Noise(rng, n, 0.3f), Noise(rng, n, 0.3f));
        float[] played = Play(new StemMixtureBalancer().Balance(stems, mixture), n - 4);
        double peak = 0;
        for (int i = 0; i < played.Length; i++) peak = Math.Max(peak, Math.Abs(played[i] - mixture[i]));
        Assert.True(20 * Math.Log10(peak + 1e-30) < -120, $"peak error {20 * Math.Log10(peak + 1e-30):F1} dBFS");
    }

    [Fact]
    public void Muting_a_stem_removes_that_stems_estimate()
    {
        var rng = new Random(11);
        const int n = 4800;
        var mixture = Noise(rng, n, 0.9f);
        var drums = Noise(rng, n, 0.3f);
        var stems = new StemSamples(drums, Noise(rng, n, 0.3f), Noise(rng, n, 0.3f), Noise(rng, n, 0.3f));
        float[] played = Play(new StemMixtureBalancer().Balance(stems, mixture), n - 4,
            prepared => prepared.SetGain(Drums, 0f));
        for (int i = 0; i < played.Length; i++)
            Assert.Equal(mixture[i] - drums[i], played[i], 1e-5f);
    }

    [Fact]
    public void Without_a_mixture_the_stems_are_untouched()
    {
        var other = new float[] { 0.1f, 0.2f, 0.3f, 0.4f };
        var stems = new StemSamples(new float[4], new float[4], new float[4], other);
        new StemMixtureBalancer().Balance(stems, null);
        Assert.Equal(new[] { 0.1f, 0.2f, 0.3f, 0.4f }, other);
    }

    [Fact]
    public void Past_the_mixture_end_the_stems_cancel_to_silence()
    {
        var stems = new StemSamples(
            Enumerable.Repeat(0.1f, 40).ToArray(), Enumerable.Repeat(0.2f, 40).ToArray(),
            Enumerable.Repeat(0.3f, 40).ToArray(), Enumerable.Repeat(0.4f, 40).ToArray());
        var mixture = Enumerable.Repeat(0.5f, 20).ToArray();
        new StemMixtureBalancer().Balance(stems, mixture);

        for (int i = 0; i < 40; i++)
        {
            float sum = stems.Drums.Span[i] + stems.Vocals.Span[i] + stems.Bass.Span[i] + stems.Other.Span[i];
            Assert.Equal(i < 20 ? 0.5f : 0f, sum, 1e-6f);
        }
    }
}
