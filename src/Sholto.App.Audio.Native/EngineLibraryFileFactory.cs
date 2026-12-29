using System.Reflection;

namespace Sholto.App.Audio.Native;

/// <summary>The file in <paramref name="folder"/> (the program's own), and the hash the build wrote into this assembly.</summary>
public sealed class EngineLibraryFileFactory(string folder) : IEngineLibraryFileFactory
{
    private const string HashKey = "SholtoEngineSha256";

    private readonly string _folder = folder;

    public IEngineLibraryFile Create() => new EngineLibraryFile(_folder,
        typeof(EngineLibraryFileFactory).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == HashKey)?.Value);
}
