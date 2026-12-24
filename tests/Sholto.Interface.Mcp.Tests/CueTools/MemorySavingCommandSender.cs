using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tests.Doubles;

namespace Sholto.Interface.Mcp.Tests.CueTools;

/// <summary>Records every Command and, like the app, has the new point in the snapshot (under its provisional id) before
/// <see cref="AddMarker"/> returns, and an edit of it before <see cref="UpdateMemoryPoint"/> does.</summary>
public sealed class MemorySavingCommandSender(RecordingCommandSender recorder, IAppSnapshot snapshot, MemoryPoint point) : ICommandSender
{
    private readonly RecordingCommandSender _recorder = recorder;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly MemoryPoint _point = point;

    public void Send<T>(in T command) where T : struct, ICommand
    {
        _recorder.Send(command);
        switch (command)
        {
            case AddMarker add:
                _snapshot.Deck(add.Deck).MemoryPoints = [.. _snapshot.Deck(add.Deck).MemoryPoints, _point];
                break;
            case UpdateMemoryPoint update:
                _snapshot.Deck(update.Deck).MemoryPoints =
                    [.. _snapshot.Deck(update.Deck).MemoryPoints.Select(p => p.Id == update.Point.Id ? update.Point : p)];
                break;
        }
    }

    /// <summary>The library answers: the point takes its real id.</summary>
    public void Confirm(int deck, int id) => _snapshot.Deck(deck).MemoryPoints =
        [.. _snapshot.Deck(deck).MemoryPoints.Select(p => p.Id == _point.Id ? p with { Id = id } : p)];
}
