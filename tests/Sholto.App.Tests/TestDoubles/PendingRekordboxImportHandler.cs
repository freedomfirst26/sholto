using Sholto.Data;
using Sholto.Data.RekordboxImport;

namespace Sholto.App.Tests;

/// <summary>Stands in for the rekordbox import's <see cref="ImportRekordboxLibrary"/> handler before it exists
/// (rekordbox import plan, task A1 vs B1). Drops every command. Task B1 registers the real handler and deletes
/// this.</summary>
internal sealed class PendingRekordboxImportHandler : ICommandHandler<ImportRekordboxLibrary>
{
    public void Handle(in ImportRekordboxLibrary command)
    {
    }
}
