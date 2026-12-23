using Sholto.Data.Messaging;

namespace Sholto.Data.Recording;

/// <summary>The chosen recording folder could not be written, so this recording went to the default folder instead.
/// Fact: published once per recording that fell back, not replayed. The choice itself is kept and tried again next
/// time.</summary>
/// <param name="Folder">The chosen folder that could not be written.</param>
/// <param name="FallbackFolder">The default folder the recording went to instead.</param>
/// <param name="Reason">Why the chosen folder could not be written.</param>
public readonly record struct MixRecordingFolderUnavailable(string Folder, string FallbackFolder, string Reason) : IEvent;
