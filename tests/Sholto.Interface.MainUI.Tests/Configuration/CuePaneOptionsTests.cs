using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.Tests.Configuration;

public class CuePaneOptionsTests
{
    [Fact]
    public void Defaults_are_the_slide_timings()
    {
        var o = new CuePaneOptions();
        Assert.Equal(240, o.SlideMs);
        Assert.Equal(170, o.CloseMs);
        Assert.Equal(110, o.HoverMs);
        Assert.Equal(0.3, o.FlagGrowShare);
    }
}
