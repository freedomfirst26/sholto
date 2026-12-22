using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Tooling;

/// <summary>The three kinds of outcome: finished, settling, and waiting on a condition.</summary>
public sealed class ToolOutcomeTests
{
    private readonly ToolResult _result = new(false, "{}");

    [Fact]
    public void A_result_outcome_is_finished()
    {
        var outcome = new ToolOutcome(_result);

        Assert.Same(_result, outcome.Result);
        Assert.Null(outcome.Ready);
        Assert.Null(outcome.Then);
    }

    [Fact]
    public void A_settle_outcome_has_no_condition()
    {
        var outcome = new ToolOutcome(() => _result);

        Assert.Null(outcome.Result);
        Assert.Null(outcome.Ready);
        Assert.Same(_result, outcome.Then!(false));
    }

    [Fact]
    public void A_waiting_outcome_keeps_its_condition_and_timeout()
    {
        Func<bool> ready = () => true;
        Func<bool, ToolResult> then = met => new ToolResult(!met, "{}");

        var outcome = new ToolOutcome(ready, TimeSpan.FromSeconds(3), then);

        Assert.Null(outcome.Result);
        Assert.Same(ready, outcome.Ready);
        Assert.Equal(TimeSpan.FromSeconds(3), outcome.Timeout);
        Assert.Same(then, outcome.Then);
    }
}
