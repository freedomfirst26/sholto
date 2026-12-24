using Sholto.Data.SetLists;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary>Pairs a set list write with its answer.</summary>
public interface ISetListReplies
{
    /// <summary>The answer to the write with this id. Call before sending the command: the answer may come at once.</summary>
    Task<SetListWriteFinished> Expect(Guid requestId);
}
