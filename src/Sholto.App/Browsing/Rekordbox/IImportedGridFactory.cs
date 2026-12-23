using Sholto.App.Analysis.Stores;
using Sholto.App.Library.Rekordbox;

namespace Sholto.App.Browsing.Rekordbox;

/// <summary>Turns a rekordbox grid's tempo points into an <see cref="ImportedGrid"/>, when Sholto can hold it.</summary>
public interface IImportedGridFactory
{
    /// <summary>The grid, or null when there are no tempo points, the tempo varies, the meter is not 4/4, or the
    /// tempo is outside 20-400 BPM.</summary>
    ImportedGrid? Create(IReadOnlyList<RekordboxTempo> tempos);
}
