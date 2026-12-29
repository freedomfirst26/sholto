using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary>Sends one write to a set list and turns its answer into a tool's outcome.</summary>
public interface ISetListWrites
{
    /// <param name="requestId">The id <paramref name="command"/> carries.</param>
    ToolOutcome Send<T>(Guid requestId, in T command) where T : struct, ICommand;
}
