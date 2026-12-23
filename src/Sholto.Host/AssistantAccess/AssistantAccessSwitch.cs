using Sholto.App.Lifecycle;
using Sholto.Data.Assistant;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp;

namespace Sholto.Host.AssistantAccess;

public sealed class AssistantAccessSwitch(IMcpAdapterFactory adapters, ILibraryDatabase database, IPersistedSwitch saved,
    bool startsOn, IEventPublisher publisher, ILog log) : IAssistantAccessSwitch
{
    public void Start() => publisher.Publish(new AssistantAccessChanged(false, "stub"));
    public void Handle(in SetAssistantAccess command) { }
    public void Dispose() { }
}
