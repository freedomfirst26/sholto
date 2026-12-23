using System.Text.Json;
using Sholto.Data.SetLists;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary>Writes a whole set list into a reply.</summary>
public interface ISetListReplyWriter
{
    void Write(Utf8JsonWriter json, SetListDetail detail);
}
