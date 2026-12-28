using Sholto.App.Audio.Native;
using Sholto.Interface.Bench.Scripts;

namespace Sholto.App.Audio.Native.Tests;

/// <summary>The sample sent to the engine for a seek time is the one SoundFlow's player chose, so cues and loops saved with
/// the earlier engine fall where they did. The values below are that arithmetic's, held to SoundFlow 1.4.2's own player
/// while Sholto still had it.</summary>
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

    // Interleaved samples in the track, the time asked for in ticks, the sample it lands on.
    [Theory]
    [InlineData(96000, -10000000L, 0L)]
    [InlineData(96000, 0L, 0L)]
    [InlineData(96000, 10000000L, 95998L)]
    [InlineData(96000, 60000000L, 95998L)]
    [InlineData(96000, 5433012L, 52156L)]
    [InlineData(96000, 2530829L, 24294L)]
    [InlineData(96000, 6624039L, 63590L)]
    [InlineData(96000, 810111L, 7776L)]
    [InlineData(96000, 1215279L, 11666L)]
    [InlineData(96000, 8990608L, 86308L)]
    [InlineData(96000, 1579240L, 15160L)]
    [InlineData(96000, 6135241L, 58898L)]
    [InlineData(20057774, -10000000L, 0L)]
    [InlineData(20057774, 0L, 0L)]
    [InlineData(20057774, 2089351458L, 20057772L)]
    [InlineData(20057774, 2139351458L, 20057772L)]
    [InlineData(20057774, 1251527726L, 12014666L)]
    [InlineData(20057774, 124551738L, 1195696L)]
    [InlineData(20057774, 1953574602L, 18754316L)]
    [InlineData(20057774, 1089709946L, 10461216L)]
    [InlineData(20057774, 461060838L, 4426184L)]
    [InlineData(20057774, 80521324L, 773004L)]
    [InlineData(20057774, 184570285L, 1771874L)]
    [InlineData(20057774, 931247021L, 8939970L)]
    [InlineData(57612346, -10000000L, 0L)]
    [InlineData(57612346, 0L, 0L)]
    [InlineData(57612346, 6001286041L, 57612344L)]
    [InlineData(57612346, 6051286041L, 57612344L)]
    [InlineData(57612346, 1796035739L, 17241944L)]
    [InlineData(57612346, 1033639716L, 9922940L)]
    [InlineData(57612346, 2366729934L, 22720606L)]
    [InlineData(57612346, 4548844982L, 43668912L)]
    [InlineData(57612346, 2428605135L, 23314608L)]
    [InlineData(57612346, 4069265501L, 39064948L)]
    [InlineData(57612346, 4560662769L, 43782364L)]
    [InlineData(57612346, 2514881269L, 24142860L)]
    [InlineData(2, 0L, 0L)]
    [InlineData(2, 10000000L, 0L)]
    public void It_lands_where_SoundFlows_player_landed(int length, long ticks, long sample) =>
        Assert.Equal(sample, _rounding.Sample(TimeSpan.FromTicks(ticks), length, Rate));

    [Theory]
    [InlineData(2, 2.08333331e-05f)]
    [InlineData(96_000, 1f)]
    [InlineData(20_057_774, 208.93515f)]
    [InlineData(57_612_346, 600.128601f)]
    public void The_duration_is_the_one_SoundFlows_player_gave(int length, float seconds) =>
        Assert.Equal(seconds, _rounding.Duration(length, Rate));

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

}
