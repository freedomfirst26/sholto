using Avalonia.Media;

namespace Sholto.Interface.MainUI.Planted;

public sealed class PlantedGlow
{
    public IBrush Brush { get; } = Brushes.Orange;
    public Color Hex { get; } = Color.Parse("#112233");
}
