using System.Text.Json;
using Sholto.Data.SetLists;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary>Writes where the playing set stands into a reply.</summary>
public interface ISetPlayReplyWriter
{
    void Write(Utf8JsonWriter json, SetPlayChanged play);
}
