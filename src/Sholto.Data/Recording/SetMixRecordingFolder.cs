using Sholto.Data.Messaging;

namespace Sholto.Data.Recording;

/// <summary>Record the mix into <paramref name="Folder"/> from the next recording on; null (or blank) goes back to
/// the default folder. The App remembers it for the next launch and answers with
/// <see cref="MixRecordingFolderChanged"/>.</summary>
/// <param name="Folder">A full folder path, or null for the default.</param>
public readonly record struct SetMixRecordingFolder(string? Folder, Origin Origin) : ICommand;
