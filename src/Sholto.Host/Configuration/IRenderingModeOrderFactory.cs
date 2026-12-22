using Avalonia;

namespace Sholto.Host.Configuration;

interface IRenderingModeOrderFactory
{
    X11RenderingMode[] Create(string? requested);
}
