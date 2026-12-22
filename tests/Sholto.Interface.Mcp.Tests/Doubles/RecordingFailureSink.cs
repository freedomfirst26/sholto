using Sholto.Data.Messaging;

namespace Sholto.Interface.Mcp.Tests.Doubles;

/// <summary>Keeps each failure a real <see cref="DataBus"/> reports.</summary>
public sealed class RecordingFailureSink : IHandlerFailureSink
{
    public List<HandlerFailure> Failures { get; } = [];

    public void Report(in HandlerFailure failure) => Failures.Add(failure);
}
