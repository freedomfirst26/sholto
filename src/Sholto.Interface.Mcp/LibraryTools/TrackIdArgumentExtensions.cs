using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.LibraryTools;

/// <summary>Reads the <c>track_id</c> argument the tag tools share.</summary>
public static class TrackIdArgumentExtensions
{
    /// <summary>The catalog id search_library gave. The empty id means "not in the catalog", so it is refused too.</summary>
    public static Guid TrackId(this ToolArguments arguments) =>
        Guid.TryParse(arguments.Text("track_id"), out var id) && id != Guid.Empty
            ? id
            : throw new ToolArgumentException("track_id must be the track_id from search_library");
}
