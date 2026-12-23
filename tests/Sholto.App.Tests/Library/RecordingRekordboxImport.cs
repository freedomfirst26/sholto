using Sholto.App.Library.Import;
using Sholto.App.Browsing.Rekordbox;
using Sholto.Data.RekordboxImport;

namespace Sholto.App.Tests.Library;

/// <summary>A rekordbox import that records the store it was attached to and imports nothing.</summary>
internal sealed class RecordingRekordboxImport : IRekordboxImport
{
    public ILibraryImportStore? Attached { get; private set; }

    public void Attach(ILibraryImportStore store) => Attached = store;

    public void Handle(in ImportRekordboxLibrary command)
    {
    }
}
