using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Presses MEMORY and follows the point it saves until the library knows it.</summary>
public interface IMemoryPointSaver
{
    /// <summary>Saves the running loop, or with none a memory cue at the playhead, and names or colours it when asked. The
    /// answer comes once the point has the id it keeps. <paramref name="alreadySaved"/> says, for the error when nothing was
    /// saved, what may be there already.</summary>
    ToolOutcome Save(int deck, string? name, CueColour? colour, string alreadySaved, Origin origin);
}
