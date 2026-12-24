using Sholto.Data.Loops;
using Sholto.Data.Messaging;

namespace Sholto.App.Decks.Loops;

/// <summary>Executes the manual loop commands: LOOP IN, LOOP OUT, RELOOP, the edge adjust toggle and a dragged
/// loop edge.</summary>
public sealed class ManualLoopCommandHandlers(IManualLoopControl control) :
    ICommandHandler<PressLoopIn>,
    ICommandHandler<PressLoopOut>,
    ICommandHandler<Reloop>,
    ICommandHandler<ToggleLoopAdjust>,
    ICommandHandler<MoveLoopEdge>
{
    private readonly IManualLoopControl _control = control;

    public void Handle(in PressLoopIn command) => _control.PressIn(command.Deck);

    public void Handle(in PressLoopOut command) => _control.PressOut(command.Deck);

    public void Handle(in Reloop command)
    {
        if (command.ExitsRunningLoop) _control.ReloopOrExit(command.Deck);
        else _control.Reloop(command.Deck);
    }

    public void Handle(in ToggleLoopAdjust command) => _control.ToggleAdjust(command.Deck, command.Edge);

    public void Handle(in MoveLoopEdge command) => _control.MoveEdge(command.Deck, command.Edge, command.Sec);
}
