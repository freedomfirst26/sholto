using Avalonia.Media;

namespace Sholto.Interface.MainUI.Controls.Modal;

/// <summary>Builds the light veil over the blurred window behind a modal from the theme's scrim colour.</summary>
public interface IModalScrimBrushFactory
{
    SolidColorBrush Create(Color themeScrim);
}
