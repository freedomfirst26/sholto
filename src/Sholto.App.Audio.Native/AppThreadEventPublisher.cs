using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.Audio.Native;

/// <summary>Publishes on the app thread, which the bus assumes: the output is opened on a pool thread.</summary>
internal sealed class AppThreadEventPublisher(IAppThread appThread, IEventPublisher events) : IEventPublisher
{
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _events = events;

    public void Publish<T>(in T e) where T : struct, IEvent
    {
        var copy = e;
        _appThread.Post(() => _events.Publish(copy));
    }
}
