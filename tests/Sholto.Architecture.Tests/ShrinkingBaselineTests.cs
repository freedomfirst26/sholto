namespace Sholto.Architecture.Tests;

/// <summary>The baseline itself: it must fail both on a new break and on an entry that is out of date.</summary>
public sealed class ShrinkingBaselineTests
{
    private readonly ShrinkingBaseline _baseline = new("No widgets.", "Use a gadget.", "Old");

    [Fact]
    public void The_known_breaks_pass() => Assert.Null(_baseline.Problem([("Old", "Old.cs:1")]));

    [Fact]
    public void A_new_break_is_named_with_its_place_and_the_fix()
    {
        var problem = _baseline.Problem([("Old", "Old.cs:1"), ("New", "New.cs:7")]);

        Assert.NotNull(problem);
        Assert.Contains("No widgets.", problem);
        Assert.Contains("Use a gadget.", problem);
        Assert.Contains("New  (New.cs:7)", problem);
        Assert.DoesNotContain("Old.cs", problem);
    }

    [Fact]
    public void An_entry_that_is_fixed_must_leave_the_list()
    {
        var problem = _baseline.Problem([]);

        Assert.NotNull(problem);
        Assert.Contains("Delete them from the baseline", problem);
        Assert.Contains("Old", problem);
    }
}
