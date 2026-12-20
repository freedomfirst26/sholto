namespace Sholto.Interface.MainUI.Tests;

public class CuePaneOptionsTests
{
    [Fact]
    public void Defaults_are_the_slide_timings()
    {
        var o = new CuePaneOptions();
        Assert.Equal(220, o.SlideMs);
        Assert.Equal(160, o.CloseMs);
    }
}
