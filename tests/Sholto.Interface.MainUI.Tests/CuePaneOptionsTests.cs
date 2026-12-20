namespace Sholto.Interface.MainUI.Tests;

public class CuePaneOptionsTests
{
    [Fact]
    public void Defaults_are_the_closed_panel_with_its_slide()
    {
        var o = new CuePaneOptions();
        Assert.Equal(460, o.DefaultWidth);
        Assert.Equal(300, o.MinWidth);
        Assert.Equal(640, o.MaxWidth);
        Assert.Equal(16, o.TabWidth);
        Assert.Equal(120, o.CloseMs);
        Assert.Equal(150, o.SlideMs);
        Assert.False(o.StartOpen);
    }
}
