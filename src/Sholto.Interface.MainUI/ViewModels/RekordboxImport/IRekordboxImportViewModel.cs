using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.ViewModels.RekordboxImport;

/// <summary>The "Import from rekordbox" modal. It follows the App's <c>RekordboxImportChanged</c>: it opens when a
/// run starts (the phase leaves Idle), shows a line and a bar while the import works, the summary chips and the
/// songs it could not find once it finishes, or the error when it fails. Closing it does not stop the import; it
/// stays closed for the rest of that run and opens again for the next one.</summary>
public interface IRekordboxImportViewModel : IModalContent
{
    /// <summary>Hide the modal.</summary>
    void Close();

    /// <summary>The import is reading, matching or writing.</summary>
    bool IsWorking { get; }

    /// <summary>What the import is doing, e.g. "Finding your songs…"; empty when it is not working.</summary>
    string StatusLine { get; }

    /// <summary>The bar has no count to show (reading and matching).</summary>
    bool IsIndeterminate { get; }

    /// <summary>Songs written so far while writing.</summary>
    double ProgressValue { get; }

    /// <summary>Songs to write while writing; at least 1 so the bar never divides by zero.</summary>
    double ProgressMaximum { get; }

    /// <summary>The import finished: <see cref="Stats"/> and <see cref="NotFound"/> are filled.</summary>
    bool IsFinished { get; }

    /// <summary>The summary chips, in a fixed order: found, not found, hot cues, memory cues, saved loops, grids,
    /// playlists, ratings. Empty until the import finishes.</summary>
    IReadOnlyList<RekordboxImportStat> Stats { get; }

    /// <summary>At least one rekordbox song is not in the music folder.</summary>
    bool HasNotFound { get; }

    /// <summary>The rekordbox paths of the songs not in the music folder, in file order.</summary>
    IReadOnlyList<string> NotFound { get; }

    /// <summary>What Copy list puts on the clipboard: <see cref="NotFound"/>, one path per line.</summary>
    string NotFoundText { get; }

    /// <summary>The import failed: <see cref="ErrorText"/> says why.</summary>
    bool IsFailed { get; }

    /// <summary>The App's error text when the import failed; empty otherwise.</summary>
    string ErrorText { get; }

    /// <summary>Raised once when an import finishes, with the toast line, e.g. "rekordbox: 1,204 songs · 38 playlists".</summary>
    event Action<string>? Finished;
}
