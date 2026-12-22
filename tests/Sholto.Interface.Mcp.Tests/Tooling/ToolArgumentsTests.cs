using System.Text.Json;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Tooling;

/// <summary>Bad arguments are refused with a message that names the field.</summary>
public sealed class ToolArgumentsTests
{
    [Fact]
    public void Deck_two_is_index_one() =>
        Assert.Equal(1, Args("""{"deck":2}""").Deck());

    [Fact]
    public void Deck_three_is_refused() =>
        AssertRefused("deck must be 1 or 2", """{"deck":3}""", a => a.Deck());

    [Fact]
    public void A_missing_deck_is_refused() =>
        AssertRefused("deck is required", """{}""", a => a.Deck());

    [Fact]
    public void A_named_deck_uses_its_name() =>
        AssertRefused("to_deck must be 1 or 2", """{"to_deck":0}""", a => a.Deck("to_deck"));

    [Fact]
    public void Pad_eight_is_index_seven() =>
        Assert.Equal(7, Args("""{"pad":8}""").Pad());

    [Fact]
    public void Pad_zero_is_refused() =>
        AssertRefused("pad must be a whole number from 1 to 8", """{"pad":0}""", a => a.Pad());

    [Fact]
    public void A_fraction_is_not_a_whole_number() =>
        AssertRefused("pad must be a whole number from 1 to 8", """{"pad":1.5}""", a => a.Pad());

    [Fact]
    public void Text_for_a_number_is_refused() =>
        AssertRefused("value must be a number from 0 to 1", """{"value":"loud"}""", a => a.Number("value", 0, 1));

    [Fact]
    public void A_number_out_of_range_is_refused() =>
        AssertRefused("value must be a number from 0 to 1", """{"value":1.5}""", a => a.Number("value", 0, 1));

    [Fact]
    public void A_missing_optional_number_is_null() =>
        Assert.Null(Args("{}").NumberOrNull("level", 0, 1));

    [Fact]
    public void Blank_text_is_missing() =>
        AssertRefused("tag is required", """{"tag":"  "}""", a => a.Text("tag"));

    [Fact]
    public void A_number_for_text_is_refused() =>
        AssertRefused("tag must be text", """{"tag":5}""", a => a.Text("tag"));

    [Fact]
    public void An_absent_flag_is_false() =>
        Assert.False(Args("{}").Flag("confirm"));

    [Fact]
    public void Text_for_a_flag_is_refused() =>
        AssertRefused("confirm must be true or false", """{"confirm":"yes"}""", a => a.Flag("confirm"));

    [Fact]
    public void A_choice_ignores_case() =>
        Assert.Equal("mid", Args("""{"band":"MID"}""").Choice("band", ["low", "mid", "high"]));

    [Fact]
    public void An_unlisted_choice_is_refused() =>
        AssertRefused("band must be one of: low, mid, high", """{"band":"sub"}""", a => a.Choice("band", ["low", "mid", "high"]));

    [Fact]
    public void Arguments_that_are_not_an_object_are_empty() =>
        Assert.False(Args("null").Has("deck"));

    private ToolArguments Args(string json) => new(JsonDocument.Parse(json).RootElement);

    private void AssertRefused(string message, string json, Func<ToolArguments, object?> read)
    {
        var ex = Assert.Throws<ToolArgumentException>(() => read(Args(json)));
        Assert.Equal(message, ex.Message);
    }
}
