using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.AppMenu;

/// <summary>Writes the app-menu entry (a .desktop file).</summary>
public interface IAppMenuEntry
{
    /// <summary>Writes, or rewrites, the entry for the app in <paramref name="layout"/>.</summary>
    void Write(InstallLayout layout);
}
