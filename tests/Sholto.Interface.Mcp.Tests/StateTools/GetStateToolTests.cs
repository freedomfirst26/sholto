using System.Text.Json;
using Sholto.Interface.Mcp.StateTools;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.StateTools;

/// <summary><c>get_state</c>, as the factory builds it.</summary>
public sealed class GetStateToolTests
{
    private readonly RecordingToolReplies _replies = new();
    private readonly ToolHarness _harness = new();
    private readonly IMcpTool _tool;

    public GetStateToolTests() => _tool = Assert.Single(new StateToolsFactory(new FakeAppSnapshot(), _replies).Create());

    [Fact]
    public void Without_a_deck_it_answers_the_whole_state_at_once()
    {
        var outcome = _tool.Invoke(_harness.Args("{}"));

        Assert.NotNull(outcome.Result);
        Assert.Equal(["state"], _replies.Calls);
    }

    [Fact]
    public void With_a_deck_it_answers_that_deck_at_once()
    {
        var outcome = _tool.Invoke(_harness.Args("""{"deck":2}"""));

        Assert.NotNull(outcome.Result);
        Assert.Equal(["deck:1"], _replies.Calls);
    }

    [Fact]
    public void A_deck_that_does_not_exist_is_refused()
    {
        var refused = Assert.Throws<ToolArgumentException>(() => _tool.Invoke(_harness.Args("""{"deck":3}""")));

        Assert.Equal("deck must be 1 or 2", refused.Message);
        Assert.Empty(_replies.Calls);
    }

    [Fact]
    public void It_is_read_only_and_its_schema_is_an_object()
    {
        Assert.Equal("get_state", _tool.Descriptor.Name);
        Assert.True(_tool.Descriptor.ReadOnly);
        Assert.False(_tool.Descriptor.Destructive);
        Assert.Contains("memory cues", _tool.Descriptor.Description);
        Assert.Contains("saved loops", _tool.Descriptor.Description);
        using var schema = JsonDocument.Parse(_tool.Descriptor.InputSchema);
        Assert.Equal("object", schema.RootElement.GetProperty("type").GetString());
    }
}
