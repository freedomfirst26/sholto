using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Sends <see cref="ToggleKeyLock"/> for one deck, stamped with the lock's guide target id
/// (<c>deck.keylock</c>) as the control.</summary>
public sealed class DeckKeyLockCommands(int deck, ICommandSender sender) : IDeckKeyLockCommands
{
    private readonly int _deck = deck;
    private readonly ICommandSender _sender = sender;

    public void ToggleKeyLock() =>
        _sender.Send(new ToggleKeyLock(_deck, new Origin(InterfaceIds.MainUI, "deck.keylock", "click", _deck)));
}
