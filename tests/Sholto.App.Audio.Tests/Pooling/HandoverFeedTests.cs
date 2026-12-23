using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Output;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Allocation;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.Pooling;

public class HandoverFeedTests
{
    private const int Rate = 48000;
    private readonly PlaybackProviderFactory _providers = new PlaybackProviderFactoryBuilder().Build();

    private readonly TestSignals _signals = new();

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

    private const int BufferFrames = 960;

    /// <summary>A 100 Hz sine (peak 0.5) on a deck with Key lock on, played by the whole-track provider up to a peak and then
    /// by the stems. Returns the left channel and the frame the stems took over at.</summary>
    private (float[] Left, int HandoverFrame) PlayStretchedAcrossHandover(float speed, bool now)
    {
        var track = _signals.SineFrames(Rate * 2, 100);
        var scratch = _providers.CreateScratch(track, Rate);
        scratch.SetKeyLock(true);
        scratch.SetSpeed(speed);
        var feed = new HandoverFeed(scratch);
        var stems = StretchedStems(track, speed);

        const int before = 5 * BufferFrames + 120; // a quarter period past a whole number of 480-frame periods: a peak
        const int after = 5 * BufferFrames;
        var output = new float[(before + after) * 2];
        Assert.Equal(before * 2, feed.ReadBytes(output.AsSpan(0, before * 2)));
        feed.HandOverTo(stems, now);
        Assert.Equal(after * 2, feed.ReadBytes(output.AsSpan(before * 2)));
        Assert.Same(stems, feed.Current);
        return (_signals.Left(output), before);
    }

    private StemMixDataProvider StretchedStems(float[] track, float speed)
    {
        var silent = new float[track.Length];
        var stems = _providers.CreateStems(new StemSamples(track, silent, silent, silent), Rate);
        stems.SetKeyLock(true);
        stems.SetSpeed(speed);
        return stems;
    }

    [Theory]
    [InlineData(1.05f, false)]
    [InlineData(1.05f, true)]
    [InlineData(0.95f, false)]
    [InlineData(0.95f, true)]
    public void With_key_lock_stretching_the_stems_start_from_the_sample_just_played(float speed, bool now)
    {
        var (left, at) = PlayStretchedAcrossHandover(speed, now);

        Assert.True(Math.Abs(left[at - 1]) > 0.3f, $"the handover should land on a loud sample, not {left[at - 1]}");
        Assert.Equal(left[at - 1], left[at]);
        for (int i = 1; i < left.Length; i++)
            Assert.True(Math.Abs(left[i] - left[i - 1]) <= 0.05f, $"step {left[i] - left[i - 1]} at frame {i}, handover at {at}");
    }

    [Fact]
    public void A_stretched_handover_allocates_nothing_on_the_audio_thread()
    {
        var track = _signals.SineFrames(Rate * 2, 100);
        var buffer = new float[BufferFrames * 2];
        var feeds = new Queue<HandoverFeed>();
        for (int i = 0; i < 6; i++)
        {
            var scratch = _providers.CreateScratch(track, Rate);
            scratch.SetKeyLock(true);
            scratch.SetSpeed(1.05f);
            var feed = new HandoverFeed(scratch);
            feed.ReadBytes(buffer);
            feed.HandOverTo(StretchedStems(track, 1.05f), now: false);
            feeds.Enqueue(feed);
        }
        feeds.Dequeue().ReadBytes(buffer); // warm up (JIT)

        var result = new AllocationWindows(5).Measure(() => feeds.Dequeue().ReadBytes(buffer));

        Assert.True(result.AllocatingWindows <= 1, result.ToString());
    }
}
