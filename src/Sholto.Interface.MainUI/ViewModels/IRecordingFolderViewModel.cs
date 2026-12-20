using System.ComponentModel;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The Settings overlay's Recording folder card: where mix recordings are saved, a Change… that picks another
/// folder, an Open folder that shows it in the file manager, and Use default. The folder is the App's
/// (<c>MixRecordingFolderChanged</c> in, <c>SetMixRecordingFolder</c> out); this only mirrors it.</summary>
public interface IRecordingFolderViewModel : INotifyPropertyChanged
{
    /// <summary>The folder's full path; empty until the App says.</summary>
    string PathText { get; }

    /// <summary>True when no folder was chosen and recordings go to the default.</summary>
    bool IsDefault { get; }

    /// <summary>"The default folder." or "Chosen by you."</summary>
    string Detail { get; }

    /// <summary>A folder was chosen, so Use default has something to undo.</summary>
    bool CanUseDefault { get; }

    /// <summary>Why the last action or recording went wrong here; null when nothing did.</summary>
    string? Problem { get; }

    bool HasProblem { get; }

    /// <summary>The user chose <paramref name="path"/> in the OS folder picker.</summary>
    void Pick(string path);

    /// <summary>Go back to the default folder.</summary>
    void UseDefault();

    /// <summary>Show the folder in the file manager.</summary>
    void Open();
}
