using Sholto.Interface.MainUI.Controls.Wizard;
using Xunit;

namespace Sholto.Interface.MainUI.Tests.Wizard;

public sealed class WizardViewModelTests
{
    private readonly FakeWizardStep _a = new("a");
    private readonly FakeWizardStep _b = new("b");
    private readonly FakeWizardStep _c = new("c");
    private int _finished;
    private int _cancelled;

    private WizardViewModel Build() =>
        new WizardFactory().Create([_a, _b, _c], () => _finished++, () => _cancelled++, "Done");

    [Fact]
    public void StartsOnFirstStepWithProgress()
    {
        var w = Build();
        Assert.Equal(0, w.CurrentIndex);
        Assert.Equal("Step 1 of 3", w.Progress);
        Assert.False(w.CanGoBack);
        Assert.True(w.Tabs[0].IsCurrent);
    }

    [Fact]
    public void NextAdvancesWhenValidAndMarksEarlierTabsDone()
    {
        var w = Build();
        w.Next();
        Assert.Equal(1, w.CurrentIndex);
        Assert.True(w.Tabs[0].IsDone);
        Assert.False(w.Tabs[1].IsDone);
        Assert.Equal(["enter"], _b.Log);
        Assert.Equal(["leave"], _a.Log);
    }

    [Fact]
    public void NextIsBlockedWhileCurrentStepInvalid()
    {
        _a.IsValid = false;
        var w = Build();
        w.Next();
        Assert.Equal(0, w.CurrentIndex);
        Assert.False(w.CanGoNext);
        _a.IsValid = true;
        Assert.True(w.CanGoNext);
    }

    [Fact]
    public void BackIsAlwaysAllowedEvenFromAnInvalidStep()
    {
        var w = Build();
        w.Next();
        _b.IsValid = false;
        w.Back();
        Assert.Equal(0, w.CurrentIndex);
    }

    [Fact]
    public void GoToForwardNeedsEveryStepBetweenValid()
    {
        _b.IsValid = false;
        var w = Build();
        Assert.False(w.GoTo(2));
        Assert.Equal(0, w.CurrentIndex);
        _b.IsValid = true;
        Assert.True(w.GoTo(2));
        Assert.Equal(2, w.CurrentIndex);
        Assert.True(w.GoTo(0));
    }

    [Fact]
    public void GoToOutOfRangeOrSameIsIgnored()
    {
        var w = Build();
        Assert.False(w.GoTo(-1));
        Assert.False(w.GoTo(3));
        Assert.False(w.GoTo(0));
    }

    [Fact]
    public void FinishOnlyFromValidLastStep()
    {
        var w = Build();
        w.Finish();
        Assert.Equal(0, _finished);
        w.GoTo(2);
        Assert.True(w.CanFinish);
        _c.IsValid = false;
        w.Finish();
        Assert.Equal(0, _finished);
        _c.IsValid = true;
        w.Finish();
        Assert.Equal(1, _finished);
    }

    [Fact]
    public void CancelRunsCancelAction()
    {
        Build().Cancel();
        Assert.Equal(1, _cancelled);
    }

    [Fact]
    public void ButtonsLabelNextThenFinishLabel()
    {
        var w = Build();
        Assert.Equal("Next →", w.Buttons.Primary);
        w.GoTo(2);
        Assert.Equal("Done", w.Buttons.Primary);
    }

    [Fact]
    public void RestartReturnsToFirstStep()
    {
        var w = Build();
        w.GoTo(2);
        w.Restart();
        Assert.Equal(0, w.CurrentIndex);
        Assert.True(w.Tabs[0].IsCurrent);
        Assert.False(w.Tabs[0].IsDone);
    }

    [Fact]
    public void NoStepsIsRejected() =>
        Assert.Throws<ArgumentException>(() => new WizardFactory().Create([], () => { }, () => { }, "x"));
}
