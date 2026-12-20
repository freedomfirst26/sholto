namespace Sholto.Interface.MainUI.Shell;

/// <summary>Shows a folder in the desktop's file manager.</summary>
public interface IFolderOpener
{
    /// <summary>Opens <paramref name="folder"/> (made first if missing) in the file manager; false when it could not be
    /// made or the file manager could not be started.</summary>
    bool Open(string folder);
}
