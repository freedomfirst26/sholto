namespace Sholto.App.Storage.Database;

public sealed class LibraryLocation : ILibraryLocation
{
    public string DefaultDbPath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".local", "share", "sholto", "library.db");
}
