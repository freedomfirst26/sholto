using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Tests.Stems;

/// <summary>Making stems can take minutes. A mute or a level set meanwhile is on the stems when they arrive, as the pads and the
/// screen say it is.</summary>
public class StemControlBeforeStemsTests
{
    private const int Frames = 256;

    private readonly StemControl _stems = new(new RecordingDeckPlayback());

    [Fact]
    public void A_group_muted_before_the_stems_arrive_is_silent_when_they_do()
    {
        _stems.SetStemGroup(0, false);

        Assert.Equal(0f, HeardOnArrival(), 5);
    }

    [Fact]
    public void A_mute_taken_back_before_the_stems_arrive_leaves_them_whole()
    {
        _stems.SetStemGroup(0, false);
        _stems.SetStemGroup(0, true);

        Assert.True(HeardOnArrival() > 0.1f);
    }

    [Fact]
    public void A_level_set_before_the_stems_arrive_is_on_them_when_they_do()
    {
        _stems.SetStemGroupLevel(0, 0);

        Assert.Equal(0f, HeardOnArrival(), 5);
    }

    [Fact]
    public void A_new_track_forgets_what_was_set_for_the_last_one()
    {
        _stems.SetStemGroup(0, false);
        _stems.SetStemGroupLevel(0, 0);

        _stems.Reset();

        Assert.True(HeardOnArrival() > 0.1f);
    }

    /// <summary>What a drums-only track sounds like once its stems have landed.</summary>
    private float HeardOnArrival()
    {
        var drums = new float[Frames * 2];
        Array.Fill(drums, 1f);
        var silent = new float[Frames * 2];
        var arriving = new StemMixDataProvider(new StemSamples(drums, silent, silent, silent), 48000, Options.Create(new LoopOptions()));
        _stems.ApplyTo(arriving);
        var buffer = new float[64];
        arriving.ReadBytes(buffer);
        return buffer[10];
    }
}
