namespace Sholto.Interface.Mcp.Tooling;

/// <summary>Every tool the adapter offers.</summary>
public interface IToolCatalog
{
    /// <summary>The tools' descriptors, in the order the tools were given.</summary>
    IReadOnlyList<ToolDescriptor> Descriptors { get; }

    /// <summary>The tool with exactly this name (case matters), or null.</summary>
    IMcpTool? Find(string name);
}
