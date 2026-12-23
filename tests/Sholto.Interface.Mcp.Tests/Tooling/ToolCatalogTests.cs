using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Tooling;

/// <summary>Tools are found by exact name, and two may not share one.</summary>
public sealed class ToolCatalogTests
{
    [Fact]
    public void Find_returns_the_tool_with_that_exact_name()
    {
        var tool = new StubTool("play");
        var catalog = new ToolCatalog([new StubTool("pause"), tool]);

        Assert.Same(tool, catalog.Find("play"));
        Assert.Null(catalog.Find("Play"));
    }

    [Fact]
    public void A_duplicate_name_is_refused() =>
        Assert.Throws<ArgumentException>(() => new ToolCatalog([new StubTool("play"), new StubTool("play")]));

    [Fact]
    public void Descriptors_keep_the_order_given() =>
        Assert.Equal(["sync", "cue", "play"],
            new ToolCatalog([new StubTool("sync"), new StubTool("cue"), new StubTool("play")]).Descriptors.Select(d => d.Name));
}
