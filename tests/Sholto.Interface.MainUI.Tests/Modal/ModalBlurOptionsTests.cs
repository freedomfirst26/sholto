using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.Tests.Modal;

public class ModalBlurOptionsTests
{
    [Fact]
    public void Defaults_are_the_frosted_look()
    {
        var o = new ModalBlurOptions();
        Assert.Equal(14, o.BlurRadius);
        Assert.Equal(150, o.FadeMilliseconds);
        Assert.Equal(0.5, o.ScrimOpacity);
    }
}
