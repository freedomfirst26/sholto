namespace Sholto.Interface.Mcp.Tooling;

/// <summary>The fixed list of tools, looked up by name.</summary>
public sealed class ToolCatalog : IToolCatalog
{
    private readonly Dictionary<string, IMcpTool> _byName = new(StringComparer.Ordinal);

    /// <exception cref="ArgumentException">Two tools share a name.</exception>
    public ToolCatalog(IReadOnlyList<IMcpTool> tools)
    {
        foreach (var tool in tools)
            if (!_byName.TryAdd(tool.Descriptor.Name, tool))
                throw new ArgumentException($"Two tools are named {tool.Descriptor.Name}.", nameof(tools));
        Descriptors = [.. tools.Select(tool => tool.Descriptor)];
    }

    public IReadOnlyList<ToolDescriptor> Descriptors { get; }

    public IMcpTool? Find(string name) => _byName.GetValueOrDefault(name);
}
