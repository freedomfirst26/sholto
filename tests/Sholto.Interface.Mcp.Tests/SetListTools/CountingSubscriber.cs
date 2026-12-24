using Sholto.Data.Messaging;

namespace Sholto.Interface.Mcp.Tests.SetListTools;

/// <summary>Subscribes on the bus behind it and counts the subscriptions still held.</summary>
internal sealed class CountingSubscriber(IEventSubscriber inner) : IEventSubscriber
{
    private readonly IEventSubscriber _inner = inner;

    public int Held { get; private set; }

    public IDisposable Subscribe<T>(IEventHandler<T> handler) where T : struct, IEvent
    {
        Held++;
        return new Subscription(this, _inner.Subscribe(handler));
    }

    private sealed class Subscription(CountingSubscriber owner, IDisposable inner) : IDisposable
    {
        private readonly CountingSubscriber _owner = owner;
        private readonly IDisposable _inner = inner;

        public void Dispose()
        {
            _owner.Held--;
            _inner.Dispose();
        }
    }
}
