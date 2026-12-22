using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;

namespace Sholto.App.Decks.MemoryCues;

/// <summary>Executes the memory commands: MEMORY, CUE/LOOP CALL (halve / double a running loop, else call a memory
/// point), DELETE, and the screen's call, edit and delete of one point.</summary>
public sealed class MemoryCommandHandlers(IDecks decks, IDeckMemory memory) :
    ICommandHandler<AddMarker>,
    ICommandHandler<PressCueLoopCall>,
    ICommandHandler<DeleteCalledMemory>,
    ICommandHandler<CallMemoryPoint>,
    ICommandHandler<UpdateMemoryPoint>,
    ICommandHandler<DeleteMemoryPoint>
{
    private readonly IDecks _decks = decks;
    private readonly IDeckMemory _memory = memory;

    public void Handle(in AddMarker command) => _memory.Save(command.Deck);

    public void Handle(in PressCueLoopCall command)
    {
        var looping = _decks.DeckFor(command.Deck).Looping;
        if (looping.ActiveLoop is not null)
        {
            if (command.Direction == CallDirection.Previous) looping.HalveLoop();
            else looping.DoubleLoop();
            return;
        }
        _memory.Call(command.Deck, command.Direction);
    }

    public void Handle(in DeleteCalledMemory command) => _memory.DeleteCalled(command.Deck);

    public void Handle(in CallMemoryPoint command) => _memory.CallPoint(command.Deck, command.Id);

    public void Handle(in UpdateMemoryPoint command) => _memory.Update(command.Deck, command.Point);

    public void Handle(in DeleteMemoryPoint command) => _memory.Delete(command.Deck, command.Id);
}
