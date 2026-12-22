using Avalonia.Media;
using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.Tests.Modal;

public class ModalScrimBrushFactoryTests
{
    [Fact]
    public void Scales_the_theme_scrim_alpha_and_keeps_its_colour()
    {
        var factory = new ModalScrimBrushFactory(Options.Create(new ModalBlurOptions { ScrimOpacity = 0.5 }));
        var brush = factory.Create(Color.FromArgb(0xA0, 1, 2, 3));
        Assert.Equal(Color.FromArgb(0x50, 1, 2, 3), brush.Color);
    }

    [Fact]
    public void Zero_opacity_is_no_veil()
    {
        var factory = new ModalScrimBrushFactory(Options.Create(new ModalBlurOptions { ScrimOpacity = 0 }));
        Assert.Equal(0, factory.Create(Color.FromArgb(0xA0, 0, 0, 0)).Color.A);
    }
}
