using System.Text.Json;
using Sholto.Data.Analysis;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Stems;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.MixerTools;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.MixerTools;

public sealed class MixerToolsTests
{
    private readonly RecordingCommandSender _sender = new();
    private readonly FakeAppSnapshot _snapshot = new();
    private readonly RecordingToolReplies _replies = new();
    private readonly ToolHarness _harness = new();

    [Fact]
    public void Crossfader_sends_the_position_with_no_deck()
    {
        var outcome = Call("set_crossfader", """{"position":0.25}""");

        Assert.Equal([new SetCrossfader(0.25, new Origin(InterfaceIds.Mcp, "set_crossfader", "call"))], _sender.Sent);
        AssertSettles(outcome, "mixer");
    }

    [Fact]
    public void A_crossfader_position_above_one_is_refused_by_the_arguments()
    {
        Assert.Throws<ToolArgumentException>(() => Call("set_crossfader", """{"position":1.5}"""));

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Volume_sends_SetChannelVolume()
    {
        var outcome = Call("set_volume", """{"deck":2,"value":0.7}""");

        Assert.Equal([new SetChannelVolume(1, 0.7, Origin("set_volume", 1))], _sender.Sent);
        AssertSettles(outcome, "deck:1");
    }

    [Theory]
    [InlineData("low", 0)]
    [InlineData("mid", 1)]
    [InlineData("high", 2)]
    public void Eq_maps_the_band_name_and_remembers_the_value(string name, int band)
    {
        var outcome = Call("set_eq", $$"""{"deck":2,"band":"{{name}}","value":0.2}""");

        Assert.Equal([new SetEq(1, band, 0.2, Origin("set_eq", 1))], _sender.Sent);
        Assert.Equal(0.2, _snapshot.Deck(1).EqSent[band]);
        Assert.NotNull(outcome.Result);
        Assert.Equal(["deck:1:eq sent; Sholto does not report EQ back, the value shown is the one sent"], _replies.Calls);
    }

    [Fact]
    public void Filter_remembers_the_position()
    {
        var outcome = Call("set_filter", """{"deck":1,"position":0.8}""");

        Assert.Equal([new SetFilter(0, 0.8, Origin("set_filter", 0))], _sender.Sent);
        Assert.Equal(0.8, _snapshot.Deck(0).FilterSent);
        Assert.NotNull(outcome.Result);
        Assert.Equal(["deck:0:filter sent; Sholto does not report the filter back"], _replies.Calls);
    }

    [Theory]
    [InlineData("drums", 0)]
    [InlineData("vocals", 1)]
    [InlineData("instrumental", 2)]
    public void Muting_an_unmuted_stem_sends_one_ToggleStem(string name, int stem)
    {
        GiveStems(0);

        var outcome = Call("set_stem", $$"""{"deck":1,"stem":"{{name}}","muted":true}""");

        Assert.Equal([new ToggleStem(0, stem, Origin("set_stem", 0))], _sender.Sent);
        AssertSettles(outcome, "deck:0");
    }

    [Fact]
    public void Muting_a_muted_stem_is_a_no_op()
    {
        GiveStems(0);
        _snapshot.Deck(0).StemMuted[1] = true;

        var outcome = Call("set_stem", """{"deck":1,"stem":"vocals","muted":true}""");

        Assert.Empty(_sender.Sent);
        AssertSettles(outcome, "deck:0");
    }

    [Fact]
    public void Unmuting_a_muted_stem_sends_one_ToggleStem()
    {
        GiveStems(0);
        _snapshot.Deck(0).StemMuted[1] = true;

        Call("set_stem", """{"deck":1,"stem":"vocals","muted":false}""");

        Assert.Equal([new ToggleStem(0, 1, Origin("set_stem", 0))], _sender.Sent);
    }

    [Fact]
    public void A_stem_level_sends_SetStemLevel()
    {
        GiveStems(1);

        var outcome = Call("set_stem", """{"deck":2,"stem":"instrumental","level":0.4}""");

        Assert.Equal([new SetStemLevel(1, 2, 0.4, Origin("set_stem", 1))], _sender.Sent);
        AssertSettles(outcome, "deck:1");
    }

    [Fact]
    public void Muted_and_level_together_send_both()
    {
        GiveStems(0);

        Call("set_stem", """{"deck":1,"stem":"drums","muted":true,"level":0.5}""");

        Assert.Equal(
            [new ToggleStem(0, 0, Origin("set_stem", 0)), new SetStemLevel(0, 0, 0.5, Origin("set_stem", 0))],
            _sender.Sent);
    }

    [Fact]
    public void Set_stem_with_nothing_to_set_is_refused()
    {
        GiveStems(0);

        var outcome = Call("set_stem", """{"deck":1,"stem":"drums"}""");

        AssertRefused(outcome, "give muted, level or both");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Set_stem_without_stems_is_refused(bool analysed)
    {
        if (analysed) GiveAnalysis(0, hasStems: false);

        var outcome = Call("set_stem", """{"deck":1,"stem":"drums","muted":true}""");

        AssertRefused(outcome, "deck 1 has no stems for this track");
    }

    [Fact]
    public void Every_tool_has_a_schema_that_parses()
    {
        var tools = Tools();

        Assert.Equal(["set_crossfader", "set_volume", "set_eq", "set_filter", "set_stem"], tools.Select(tool => tool.Descriptor.Name));
        Assert.All(tools, tool =>
        {
            using var schema = JsonDocument.Parse(tool.Descriptor.InputSchema);
            Assert.Equal("object", schema.RootElement.GetProperty("type").GetString());
            Assert.Matches("^[a-z_]+$", tool.Descriptor.Name);
            Assert.NotEmpty(tool.Descriptor.Description);
        });
    }

    private IReadOnlyList<IMcpTool> Tools() => new MixerToolsFactory(_sender, _snapshot, _replies).Create();

    private ToolOutcome Call(string name, string arguments) =>
        Tools().Single(tool => tool.Descriptor.Name == name).Invoke(_harness.Args(arguments));

    private Origin Origin(string tool, int deck) => new(InterfaceIds.Mcp, tool, "call", deck);

    private void GiveStems(int deck) => GiveAnalysis(deck, hasStems: true);

    private void GiveAnalysis(int deck, bool hasStems) =>
        _snapshot.Deck(deck).Content = new DeckContentChanged(deck,
            new DeckTrack("/m/a.flac", "A", "X", TimeSpan.FromMinutes(5)), DeckLoadState.Loaded, true,
            new DeckAnalysis(null, 0, [], [], null, hasStems, null));

    /// <summary>The reply is made only once the app has settled, not at the call.</summary>
    private void AssertSettles(ToolOutcome outcome, string reply)
    {
        Assert.Null(outcome.Result);
        Assert.Null(outcome.Ready);
        Assert.Empty(_replies.Calls);
        _harness.Finish(outcome);
        Assert.Equal([reply], _replies.Calls);
    }

    private void AssertRefused(ToolOutcome outcome, string message)
    {
        Assert.True(outcome.Result!.IsError);
        Assert.Equal([$"error:{message}"], _replies.Calls);
        Assert.Empty(_sender.Sent);
    }
}
