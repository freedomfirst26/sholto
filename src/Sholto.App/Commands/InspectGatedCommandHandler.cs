using Sholto.Data.Messaging;

namespace Sholto.App.Commands;

/// <summary>Wraps one command's handler with the Inspect gate. Outside Inspect it is one bool check
/// and the call through, no allocation. In Inspect, a command whose origin is one of the gated
/// interfaces is not executed: it is published as <see cref="CommandReceived"/> instead. Everything
/// else (MainUI, Faceplate, Bench) always runs, and so does the release of a held control (<see cref="IHoldCommand"/>): it can
/// only let go of something, and keeping it back would leave that thing held.</summary>
public sealed class InspectGatedCommandHandler<T>(
    ICommandHandler<T> inner,
    IInspectMode inspectMode,
    IEventPublisher publisher,
    string commandName,
    string[] gatedInterfaces) : ICommandHandler<T> where T : struct, ICommand
{
    private readonly ICommandHandler<T> _inner = inner;
    private readonly IInspectMode _inspectMode = inspectMode;
    private readonly IEventPublisher _publisher = publisher;
    private readonly string _commandName = commandName;
    private readonly string[] _gatedInterfaces = gatedInterfaces;

    public void Handle(in T command)
    {
        if (!_inspectMode.IsOn || !IsGated(command.Origin.InterfaceId) || command is IHoldCommand { IsRelease: true })
        {
            _inner.Handle(in command);
            return;
        }
        _publisher.Publish(new CommandReceived(command.Origin, _commandName));
    }

    private bool IsGated(string interfaceId)
    {
        for (var i = 0; i < _gatedInterfaces.Length; i++)
            if (string.Equals(_gatedInterfaces[i], interfaceId, StringComparison.Ordinal)) return true;
        return false;
    }
}
