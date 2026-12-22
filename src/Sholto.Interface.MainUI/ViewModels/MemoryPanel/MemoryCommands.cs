using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Interface.MainUI.ViewModels.MemoryPanel;

/// <summary>Sends one deck's memory-point commands (see <see cref="IMemoryCommands"/>).</summary>
public sealed class MemoryCommands(int deck, ICommandSender sender) : IMemoryCommands
{
    private readonly int _deck = deck;
    private readonly ICommandSender _sender = sender;

    private Origin Ui(string gesture) => new(InterfaceIds.MainUI, $"deck{_deck + 1}.memory", gesture, _deck);

    public void Call(int id, string gesture) => _sender.Send(new CallMemoryPoint(_deck, id, Ui(gesture)));

    public void Update(MemoryPoint point, string gesture) => _sender.Send(new UpdateMemoryPoint(_deck, point, Ui(gesture)));

    public void Delete(int id, string gesture) => _sender.Send(new DeleteMemoryPoint(_deck, id, Ui(gesture)));

    public void MoveLoopEdge(LoopEdge edge, double sec, string gesture) => _sender.Send(new MoveLoopEdge(_deck, edge, sec, Ui(gesture)));
}
