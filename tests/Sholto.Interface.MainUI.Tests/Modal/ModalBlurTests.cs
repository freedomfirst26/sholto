using Avalonia.Controls;
using Avalonia.Media;
using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.Tests.Modal;

[Collection(AvaloniaXamlCollection.Name)]
public class ModalBlurTests
{
    private static ModalBlur Make(Control content, int fadeMs = 0) =>
        new(Options.Create(new ModalBlurOptions { BlurRadius = 12, FadeMilliseconds = fadeMs }), content);

    [Fact]
    public void An_open_modal_blurs_the_content_and_closing_clears_it()
    {
        AvaloniaTestApp.EnsureStarted();
        var content = new Border();
        var blur = Make(content);

        blur.SetActive(true);
        Assert.Equal(12, Assert.IsType<BlurEffect>(content.Effect).Radius);

        blur.SetActive(false);
        Assert.Null(content.Effect);
    }

    [Fact]
    public void With_a_fade_the_blur_starts_at_nothing()
    {
        AvaloniaTestApp.EnsureStarted();
        var content = new Border();
        var blur = Make(content, fadeMs: 150);

        blur.SetActive(true);

        Assert.Null(content.Effect);
        Assert.Equal(0, blur.Radius);
    }
}
