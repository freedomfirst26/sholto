namespace Sholto.App.Setup.Cleanup;

public interface IScratchCleaner
{
    string? DeleteFile(string path);

    string? DeleteFolder(string path);
}
