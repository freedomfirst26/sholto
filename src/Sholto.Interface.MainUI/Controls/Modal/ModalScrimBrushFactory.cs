using Avalonia.Media;
using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.Controls.Modal;

/// <summary>Builds the light veil that sits over the blurred content behind a modal: the theme's scrim colour with
/// its alpha scaled by <see cref="ModalBlurOptions.ScrimOpacity"/>.</summary>
public sealed class ModalScrimBrushFactory(IOptions<ModalBlurOptions> options) : IModalScrimBrushFactory
{
    private readonly double _opacity = Math.Clamp(options.Value.ScrimOpacity, 0, 1);

    public SolidColorBrush Create(Color themeScrim) =>
        new(Color.FromArgb((byte)Math.Round(themeScrim.A * _opacity), themeScrim.R, themeScrim.G, themeScrim.B));
}
