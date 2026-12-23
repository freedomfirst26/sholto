using Sholto.Data.Messaging;

namespace Sholto.Data.RekordboxImport;

/// <summary>The rekordbox import's state. State, a singleton (slot 0): there is at most one import.
/// <para><paramref name="Done"/> and <paramref name="Total"/> count songs while <see cref="RekordboxImportPhase.Writing"/>,
/// and are 0 otherwise. <paramref name="Report"/> says what came across once <see cref="RekordboxImportPhase.Finished"/>,
/// null before. <paramref name="Error"/> says what went wrong when <see cref="RekordboxImportPhase.Failed"/>, null
/// otherwise.</para></summary>
public readonly record struct RekordboxImportChanged(
    RekordboxImportPhase Phase,
    int Done,
    int Total,
    RekordboxImportReport? Report,
    string? Error) : IStateEvent
{
    public int Slot => 0;
}
