namespace Sholto.App.Audio.Native;

/// <summary>Builds the <see cref="IEngineLibraryFile"/> for this build of Sholto.</summary>
public interface IEngineLibraryFileFactory
{
    IEngineLibraryFile Create();
}
