using Sholto.Data.Messaging;

namespace Sholto.Data.Recording;

/// <summary>Where the next mix recording goes. State: a late subscriber is told the current folder, so a settings
/// view opened at any time shows it.</summary>
/// <param name="Folder">The full path of the folder recordings are written to.</param>
/// <param name="IsDefault">True when no folder was chosen and <paramref name="Folder"/> is the default.</param>
public readonly record struct MixRecordingFolderChanged(string Folder, bool IsDefault) : IStateEvent
{
    public int Slot => 0;
}
