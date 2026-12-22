using Sholto.App.Audio.Effects;
using SoundFlow.Enums;
using SoundFlow.Structs;
using Sholto.App.Audio.BeatFx;
using Sholto.TestSupport.Decks;
using Xunit;

namespace Sholto.App.Audio.Tests.BeatFx;

public class BeatFxCatalogTests
{
    private const int EchoChainIndex = 2;
    private const int EchoBeatsParamId = 1;

    private readonly BeatFxCatalog _catalog = new();

    [Fact]
    public void Entries_are_echo_reverb_flanger_filter_in_order()
    {
        Assert.Equal(["echo", "reverb", "flanger", "filter"], _catalog.Entries.Select(e => e.Id));
        Assert.Equal(["Echo", "Reverb", "Flanger", "Filter"], _catalog.Entries.Select(e => e.Name));
    }

    [Fact]
    public void Every_default_lies_strictly_inside_its_range()
    {
        Assert.All(_catalog.Entries, e =>
        {
            Assert.True(e.MinBeats < e.DefaultBeats, e.Id);
            Assert.True(e.DefaultBeats < e.MaxBeats, e.Id);
        });
    }

    [Fact]
    public void Echo_range_matches_the_echo_effects_beats_row()
    {
        var format = new AudioFormat { SampleRate = 48000, Channels = 2, Format = SampleFormat.F32 };
        var echo = (DeckEffect)new DeckEffectFactoryBuilder().Build().Chain[EchoChainIndex](null!, format);
        Assert.Equal("echo", echo.EffectId);
        var beats = echo.Params.ToArray().Single(p => p.Id == EchoBeatsParamId);

        var entry = _catalog.Entries.Single(e => e.Id == "echo");
        Assert.Equal(beats.Min, entry.MinBeats);
        Assert.Equal(beats.Max, entry.MaxBeats);
        Assert.Equal(beats.Default, entry.DefaultBeats);
    }
}
