using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Output;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.Pooling;

public class HandoverFeedTests
{
    private const int Rate = 48000;
    private readonly PlaybackProviderFactory _providers = new PlaybackProviderFactoryBuilder().Build();

    private static float[] Ramp(int samples)
    {
        var ramp = new float[samples];
        for (int i = 0; i < samples; i++) ramp[i] = (i % 977) / 977f - 0.5f;
        return ramp;
    }

    private float[] PlayAcrossHandover(bool now)
    {
        var track = Ramp(Rate * 2);
        var feed = new HandoverFeed(_providers.CreateScratch(track, Rate));
        var silent = new float[track.Length];
        var stems = _providers.CreateStems(new StemSamples(track, silent, silent, silent), Rate);

        var output = new float[4000];
        Assert.Equal(1000, feed.ReadBytes(output.AsSpan(0, 1000)));
        feed.HandOverTo(stems, now);
        Assert.Equal(3000, feed.ReadBytes(output.AsSpan(1000, 3000)));
        Assert.Same(stems, feed.Current);
        return output;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_stems_take_over_at_the_exact_sample_with_no_gap_or_fade(bool now)
    {
        var output = PlayAcrossHandover(now);
        Assert.Equal(Ramp(4000), output);
    }

    [Fact]
    public void Until_the_audio_thread_reads_the_old_provider_keeps_playing()
    {
        var track = Ramp(Rate);
        var scratch = _providers.CreateScratch(track, Rate);
        var feed = new HandoverFeed(scratch);
        var silent = new float[track.Length];
        feed.HandOverTo(_providers.CreateStems(new StemSamples(track, silent, silent, silent), Rate), now: false);

        Assert.Same(scratch, feed.Current);
    }
}
