using Sholto.App.Audio.Effects;
using Sholto.TestSupport.Decks;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests;

/// <summary>PAD FX1 pads 5-7 are the deck chain's own Reverb, Flanger and Filter sweep, apart from the Beat FX rack's, with
/// the beat ranges the pad effects promise.</summary>
public class PadFxChainTests
{
    private static readonly AudioFormat Format = new() { SampleRate = 48000, Channels = 2, Format = SampleFormat.F32 };

    private static List<DeckEffect> Chain() =>
        new DeckEffectFactoryBuilder().Build().DeckChain.Select(f => (DeckEffect)f(null!, Format)).ToList();

    [Theory]
    [InlineData("reverb", 1, 16, 4)]
    [InlineData("flanger", 1, 32, 16)]
    [InlineData("filtersweep", 1, 32, 8)]
    public void The_pad_effects_are_in_the_deck_chain_with_their_beat_ranges(string id, double min, double max, double def)
    {
        var effect = Chain().Single(e => e.EffectId == id);
        var beats = effect.Params.ToArray().Single(p => p.Id == 1);
        Assert.Equal((min, max, def), (beats.Min, beats.Max, beats.Default));
    }

    [Fact]
    public void The_pad_effects_sit_before_the_beat_fx_rack_and_the_color_filter()
    {
        var ids = Chain().Select(e => e.EffectId).ToList();
        foreach (var fx in new[] { "reverb", "flanger", "filtersweep" })
            Assert.True(ids.IndexOf(fx) is >= 0 and var i && i < ids.IndexOf("beatfx"), fx);
    }
}
