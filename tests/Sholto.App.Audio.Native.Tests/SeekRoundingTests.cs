using Sholto.App.Audio.Native;
using Sholto.App.Audio.Playback;
using Sholto.Interface.Bench.Scripts;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Components;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>The sample sent to the engine for a seek time is the one SoundFlow's player would have chosen.</summary>
public sealed class SeekRoundingTests
{
    private const int Rate = 48000;
    private readonly SoundFlowSeekRounding _rounding = new();

    public static TheoryData<int> Lengths =>
    [
        2,
        96_000,
        // Three and a half minutes, and ten minutes and a bit: single precision steps are wider than a sample there.
        3 * 60 * Rate * 2 + 2_777_774,
        10 * 60 * Rate * 2 + 12_346,
    ];

    [Theory]
    [MemberData(nameof(Lengths))]
    public void It_lands_where_SoundFlows_own_player_lands(int length)
    {
        using var engine = new MiniAudioEngine();
        var provider = new RecordingSeekProvider(length);
        var player = new SoundPlayer(engine, new SoundFlowDeckFormat().Value, provider);

        foreach (var time in Times(length))
        {
            player.Seek(time);

            Assert.True(provider.Position == _rounding.Sample(time, length, Rate),
                $"{time.Ticks} ticks of {length}: SoundFlow {provider.Position}, here {_rounding.Sample(time, length, Rate)}");
        }
        Assert.Equal(player.Duration, _rounding.Duration(length, Rate));
    }

    [Theory]
    [MemberData(nameof(Lengths))]
    public void It_agrees_with_the_time_finder_of_the_scripts(int length)
    {
        var finder = new SeekTimeFinder();
        var duration = _rounding.Duration(length, Rate);
        var step = Math.Max(2, length / 500 / 2 * 2);

        for (long sample = 0; sample < length - 2; sample += step)
        {
            TimeSpan time;
            try
            {
                time = finder.Find(sample, duration, length);
            }
            catch (InvalidOperationException)
            {
                // In a long track single precision skips some frames: no time lands on them.
                continue;
            }
            Assert.Equal(sample, _rounding.Sample(time, length, Rate));
        }
    }

    [Fact]
    public void A_seek_past_the_end_lands_on_the_last_frame() =>
        Assert.Equal(95_998, _rounding.Sample(TimeSpan.FromSeconds(9), 96_000, Rate));

    // Both ends, negative and past the end, and many places between, on and off the frame grid.
    private IEnumerable<TimeSpan> Times(int length)
    {
        double seconds = length / 2.0 / Rate;
        yield return TimeSpan.FromSeconds(-1);
        yield return TimeSpan.Zero;
        yield return TimeSpan.FromSeconds(seconds);
        yield return TimeSpan.FromSeconds(seconds + 5);
        var random = new Random(7);
        for (int i = 0; i < 2_000; i++)
        {
            yield return TimeSpan.FromSeconds(random.NextDouble() * seconds);
            yield return TimeSpan.FromSeconds(random.Next(Math.Max(1, length / 2)) / (double)Rate);
        }
    }
}
