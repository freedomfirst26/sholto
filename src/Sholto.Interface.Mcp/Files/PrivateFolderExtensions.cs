namespace Sholto.Interface.Mcp.Files;

/// <summary>Folders only this user can open.</summary>
internal static class PrivateFolderExtensions
{
    private const UnixFileMode PrivateFolder = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    /// <summary>Creates the folder if it is missing and closes it (0700) to everyone but the user either way.</summary>
    public static void EnsurePrivate(this DirectoryInfo folder)
    {
        if (OperatingSystem.IsWindows())
        {
            folder.Create();
            return;
        }

        Directory.CreateDirectory(folder.FullName, PrivateFolder);
        File.SetUnixFileMode(folder.FullName, PrivateFolder);
    }
}
