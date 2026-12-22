using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.Tests.Configuration;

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
