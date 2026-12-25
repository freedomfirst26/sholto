using Sholto.Data.Messaging;

namespace Sholto.App.Audio.Native.Tests;

internal sealed class RecordingPublisher : IEventPublisher
{
    public List<IEvent> Published { get; } = [];

    public void Publish<T>(in T e) where T : struct, IEvent => Published.Add(e);
}
