using Sholto.App.Setup.Releases;

namespace Sholto.App.Setup.AppMenu;

/// <summary>Builds the text of the Linux app-menu entry (a freedesktop <c>.desktop</c> file).</summary>
public interface IDesktopEntryFactory
{
    /// <summary>The entry for the app in <paramref name="layout"/>; an <c>Icon=</c> line only when
    /// <paramref name="iconPath"/> is given.</summary>
    string Create(InstallLayout layout, string? iconPath);
}
