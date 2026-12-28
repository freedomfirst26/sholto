namespace Sholto.App.Audio.Native;

/// <summary>The library file about to be loaded.</summary>
public interface IEngineLibraryFile
{
    /// <summary>Why the file may not be loaded, or null when it is the one this build of Sholto was made with.</summary>
    string? Refusal();
}
