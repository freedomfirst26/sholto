namespace Sholto.App.Setup.Cleanup;

public sealed class ScratchCleaner : IScratchCleaner
{
    public string? DeleteFile(string path) => ProblemWith(() =>
    {
        if (File.Exists(path)) File.Delete(path);
    });

    public string? DeleteFolder(string path) => ProblemWith(() =>
    {
        if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
    });

    private string? ProblemWith(Action delete)
    {
        try
        {
            delete();
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return e.Message;
        }
    }
}
