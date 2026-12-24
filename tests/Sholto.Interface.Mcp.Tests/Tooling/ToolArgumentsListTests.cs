using System.Text.Json;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Tooling;

/// <summary>Reading arrays: a refusal names the field and the item.</summary>
public sealed class ToolArgumentsListTests
{
    private const string A = "aaaaaaaa-0000-0000-0000-000000000001";
    private const string B = "aaaaaaaa-0000-0000-0000-000000000002";

    [Fact]
    public void Objects_are_read_in_order()
    {
        var songs = Args("""{"songs":[{"bar":4},{"bar":8}]}""").Objects("songs", 1, 2);

        Assert.Equal([4, 8], songs.Select(song => song.Whole("bar", 0, 10)));
    }

    [Theory]
    [InlineData("""{}""", "songs is required")]
    [InlineData("""{"songs":{"bar":4}}""", "songs must be a list")]
    [InlineData("""{"songs":[{},5]}""", "songs[1] must be an object")]
    [InlineData("""{"songs":[{},null]}""", "songs[1] must be an object")]
    [InlineData("""{"songs":[]}""", "songs must have 1 to 2 items, not 0")]
    [InlineData("""{"songs":[{},{},{}]}""", "songs must have 1 to 2 items, not 3")]
    public void Objects_refuses(string json, string message) =>
        AssertRefused(message, () => Args(json).Objects("songs", 1, 2));

    [Theory]
    [InlineData("""{"songs":[{"bar":1},{}]}""", "songs[1].bar is required")]
    [InlineData("""{"songs":[{"bar":1},{"bar":11}]}""", "songs[1].bar must be a whole number from 0 to 10")]
    public void A_bad_field_inside_an_object_is_named_with_its_item(string json, string message)
    {
        var songs = Args(json).Objects("songs", 1, 2);

        AssertRefused(message, () => songs[1].Whole("bar", 0, 10));
    }

    [Fact]
    public void Ids_are_read_in_order() =>
        Assert.Equal([Guid.Parse(B), Guid.Parse(A)], Args($$"""{"ids":["{{B}}","{{A}}"]}""").Ids("ids", 1, 2));

    [Theory]
    [InlineData("""{}""", "ids is required")]
    [InlineData($$"""{"ids":"{{A}}"}""", "ids must be a list")]
    [InlineData($$"""{"ids":["{{A}}","nope"]}""", "ids[1] must be an id")]
    [InlineData($$"""{"ids":["{{A}}",7]}""", "ids[1] must be an id")]
    [InlineData("""{"ids":["00000000-0000-0000-0000-000000000000"]}""", "ids[0] must be an id")]
    [InlineData($$"""{"ids":["{{A}}","{{B}}","{{A}}"]}""", "ids[2] repeats ids[0]")]
    [InlineData("""{"ids":[]}""", "ids must have 1 to 3 items, not 0")]
    [InlineData("""{"ids":[1,2,3,4]}""", "ids must have 1 to 3 items, not 4")]
    public void Ids_refuses(string json, string message) =>
        AssertRefused(message, () => Args(json).Ids("ids", 1, 3));

    [Fact]
    public void Choices_are_the_allowed_words_and_none_when_left_out()
    {
        string[] allowed = ["drums", "vocals"];

        Assert.Equal(["vocals", "drums"], Args("""{"stems":["Vocals","drums"]}""").Choices("stems", allowed));
        Assert.Empty(Args("{}").Choices("stems", allowed));
        Assert.Empty(Args("""{"stems":[]}""").Choices("stems", allowed));
        AssertRefused("stems must be a list", () => Args("""{"stems":"drums"}""").Choices("stems", allowed));
        AssertRefused("stems[1] must be one of: drums, vocals", () => Args("""{"stems":["drums","bass"]}""").Choices("stems", allowed));
        AssertRefused("stems[1] is given twice", () => Args("""{"stems":["drums","drums"]}""").Choices("stems", allowed));
    }

    private ToolArguments Args(string json) => new(JsonDocument.Parse(json).RootElement);

    private void AssertRefused(string message, Func<object?> read) =>
        Assert.Equal(message, Assert.Throws<ToolArgumentException>(read).Message);
}
