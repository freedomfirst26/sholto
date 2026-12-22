using Sholto.Data.Messaging;

namespace Sholto.TestSupport.Diagnostics;

internal sealed class RecordingHandler<T> : IEventHandler<T> where T : struct, IEvent
{
    public List<T> Received { get; } = [];

    public void Handle(in T e) => Received.Add(e);
}
