using Sholto.Data.Messaging;

namespace Sholto.Interface.Mcp.Tests.Doubles;

/// <summary>Keeps every Command sent, boxed, in order.</summary>
public sealed class RecordingCommandSender : ICommandSender
{
    public List<object> Sent { get; } = [];

    public void Send<T>(in T command) where T : struct, ICommand => Sent.Add(command);
}
