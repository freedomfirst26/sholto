using Sholto.Data.Assistant;
using Sholto.Data.Messaging;

namespace Sholto.Host.AssistantAccess;

/// <summary>The AI assistant switch: owns the MCP adapter, which exists only while the switch is on. App thread only.
/// Dispose drops the adapter for good.</summary>
public interface IAssistantAccessSwitch : ICommandHandler<SetAssistantAccess>, IDisposable
{
    /// <summary>Takes up the saved choice. Nothing listens before this, and a command sent earlier is ignored. Call it before
    /// the library database opens: a saved "off" is read first.</summary>
    void Start();
}
