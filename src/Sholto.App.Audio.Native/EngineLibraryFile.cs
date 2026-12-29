using System.Security.Cryptography;

namespace Sholto.App.Audio.Native;

/// <summary><c>libsholto_engine.so</c> beside Sholto, held to the SHA-256 the build wrote into this assembly.</summary>
internal sealed class EngineLibraryFile(string folder, string? expectedSha256) : IEngineLibraryFile
{
    public const string FileName = "libsholto_engine.so";

    private readonly string _folder = folder;
    private readonly string? _expected = expectedSha256;

    public string? Refusal()
    {
        var path = Path.Combine(_folder, FileName);
        if (_expected is null) return "this build of Sholto was made without the library";
        try
        {
            using var file = File.OpenRead(path);
            var found = Convert.ToHexStringLower(SHA256.HashData(file));
            return found == _expected ? null : $"{path} has SHA-256 {found}, this build of Sholto needs {_expected}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $"{path} could not be read: {ex.Message}";
        }
    }
}
