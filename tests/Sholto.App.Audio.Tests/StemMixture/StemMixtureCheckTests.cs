using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Stems;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.StemMixture;

/// <summary>Which stems the decks subtract from the track, and what they do with the others.</summary>
public class StemMixtureCheckTests
{
    private const int Samples = 2 * 48000 * 30;
    private readonly RecordingLogFactory _logs = new();
    private readonly float[][] _parts;
    private readonly float[] _mixture = new float[Samples];

    public StemMixtureCheckTests()
    {
        var random = new Random(4);
        _parts = new[] { 0.3f, 0.1f, 0.15f, 0.1f }.Select(level =>
        {
            var part = new float[Samples];
            float low = 0;
            for (int i = 0; i < Samples; i++)
            {
                low += 0.3f * ((float)(random.NextDouble() * 2 - 1) - low);
                part[i] = low * level;
            }
            return part;
        }).ToArray();
        foreach (var part in _parts)
            for (int i = 0; i < Samples; i++) _mixture[i] += part[i];
    }

    private static StemMixtureCheck Check() => new(Options.Create(new StemMixtureOptions()));

    private StemSamples Stems(float drumsLevel = 1) =>
        new(_parts[0].Select(s => s * drumsLevel).ToArray(), [.. _parts[1]], [.. _parts[2]], [.. _parts[3]]);

    private static StemSamples Late(StemSamples stems, int frames)
    {
        foreach (var stem in new[] { stems.Drums, stems.Vocals, stems.Bass, stems.Other })
        {
            stem.Span[..^(frames * 2)].CopyTo(stem.Span[(frames * 2)..]);
            stem.Span[..(frames * 2)].Clear();
        }
        return stems;
    }

    private CheckedStemMixtureBalancer Balancer() => new(new StemMixtureBalancer(), Check(), _logs.Create("Deck"));

    [Fact]
    public void Options_defaults_are_pinned()
    {
        var o = new StemMixtureOptions();
        Assert.Equal(-25, o.MaxLeftoverDb);
        Assert.Equal(16, o.Stretches);
        Assert.Equal(TimeSpan.FromSeconds(1), o.StretchLength);
        Assert.Equal(TimeSpan.FromMilliseconds(50), o.MaxLag);
    }

    [Fact]
    public void Matching_stems_agree_and_all_up_play_the_track()
    {
        // As good as a real model gets: about -37 dB left over.
        var stems = Stems(drumsLevel: 0.985f);
        Assert.True(Check().Check(stems, _mixture).Agrees);

        var provider = new PlaybackProviderFactoryBuilder().Build().CreateStems(Balancer().Balance(stems, _mixture), 48000);
        var played = new float[96000];
        for (int filled = 0; filled < played.Length;) filled += provider.ReadBytes(played.AsSpan(filled));
        for (int i = 0; i < played.Length; i++) Assert.Equal(_mixture[i], played[i], 1e-6f);
        Assert.Empty(_logs.Lines);
    }

    [Theory]
    [InlineData(1.51f)] // the two real tracks
    [InlineData(1.301f)]
    public void Drums_that_lost_their_level_do_not_agree(float divisor)
    {
        var agreement = Check().Check(Stems(1 / divisor), _mixture);

        Assert.False(agreement.Agrees);
        Assert.True(agreement.LevelDb > 0.5);
        Assert.Equal(0, agreement.LagFrames);
    }

    [Theory]
    [InlineData(1203)]
    [InlineData(-1203)]
    [InlineData(5)]
    public void Stems_out_of_time_do_not_agree_and_the_shift_is_found(int frames)
    {
        var stems = Stems();
        var mixture = _mixture;
        if (frames > 0) Late(stems, frames);
        else mixture = [.. new float[-frames * 2], .. _mixture[..^(-frames * 2)]];

        var agreement = Check().Check(stems, mixture);

        Assert.False(agreement.Agrees);
        Assert.Equal(frames, agreement.LagFrames);
    }

    [Fact]
    public void Stems_that_do_not_match_keep_the_models_other_and_say_why()
    {
        var stems = Late(Stems(), 1203);
        var other = stems.Other.Span.ToArray();

        Balancer().Balance(stems, _mixture);

        Assert.Equal(other, stems.Other.Span.ToArray());
        var line = Assert.Single(_logs.Lines);
        Assert.Equal(Sholto.Data.Logging.LogLevel.Warn, line.Level);
        Assert.Contains("dB left over", line.Message);
        Assert.Contains("1203 samples late", line.Message);
    }

    [Fact]
    public void Stems_not_at_their_true_level_are_never_subtracted()
    {
        var stems = Stems();
        var old = new StemSamples(stems.Drums, stems.Vocals, stems.Bass, stems.Other) { AtTrueLevel = false };

        Balancer().Balance(old, _mixture);

        Assert.Equal(_parts[3], old.Other.Span.ToArray());
    }

    [Fact]
    public void Silence_and_very_short_tracks_are_handled()
    {
        Assert.True(Check().Check(new StemSamples(new float[8], new float[8], new float[8], new float[8]), new float[8]).Agrees);
        Assert.False(Check().Check(new StemSamples([1, 1], [0, 0], [0, 0], [0, 0]), new float[2]).Agrees);
        Assert.True(Check().Check(new StemSamples([], [], [], []), new float[8]).Agrees);
    }
}
