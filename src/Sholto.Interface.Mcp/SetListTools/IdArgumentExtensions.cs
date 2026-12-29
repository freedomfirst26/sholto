using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary>Reads id arguments. The empty id means "none", so it is refused.</summary>
internal static class IdArgumentExtensions
{
    /// <summary>A required id. <paramref name="path"/> goes before the name in a refusal, as in <c>songs[2].</c></summary>
    public static Guid Id(this ToolArguments arguments, string name, string path = "") =>
        Guid.TryParse(arguments.Text(name), out var id) && id != Guid.Empty
            ? id
            : throw new ToolArgumentException($"{path}{name} must be an id");

    /// <summary>An optional id: <see cref="Guid.Empty"/> when it is absent.</summary>
    public static Guid IdOrEmpty(this ToolArguments arguments, string name, string path = "") =>
        arguments.Has(name) ? arguments.Id(name, path) : Guid.Empty;
}
