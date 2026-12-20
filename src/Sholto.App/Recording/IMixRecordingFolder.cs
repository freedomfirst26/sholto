namespace Sholto.App.Recording;

/// <summary>Where the next mix recording goes: the DJ's chosen folder (Settings ▸ Settings… ▸ Recording folder), or the
/// default. Remembered across launches.</summary>
public interface IMixRecordingFolder
{
    /// <summary>The chosen folder, or the default when none was chosen. Read on the app thread.</summary>
    string Current { get; }

    /// <summary>The folder recordings go to when the chosen one cannot be written.</summary>
    string Default { get; }

    /// <summary>True when no folder was chosen.</summary>
    bool IsDefault { get; }

    /// <summary>Publishes the current folder and, on its own task, restores the saved choice once the database has
    /// opened.</summary>
    void Start();
}
