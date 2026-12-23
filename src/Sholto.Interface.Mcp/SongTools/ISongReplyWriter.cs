using System.Text.Json;
using Sholto.Data.SetLists;

namespace Sholto.Interface.Mcp.SongTools;

/// <summary>Writes what is known about one song into a reply.</summary>
public interface ISongReplyWriter
{
    /// <summary>One JSON object.</summary>
    void Write(Utf8JsonWriter json, SongProfile song);
}
