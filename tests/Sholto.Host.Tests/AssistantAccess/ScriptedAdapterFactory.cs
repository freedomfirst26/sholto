using Sholto.Interface.Mcp;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>Makes <see cref="ScriptedAdapter"/>s that behave as the test says, and keeps them.</summary>
internal sealed class ScriptedAdapterFactory : IMcpAdapterFactory
{
    public Action OnCreate { get; set; } = () => { };

    public Func<string?> OnStart { get; set; } = () => null;

    public Action OnDispose { get; set; } = () => { };

    public List<ScriptedAdapter> Made { get; } = [];

    public int Open => Made.Count(adapter => adapter.Starts > adapter.Disposals);

    public IMcpAdapter Create()
    {
        OnCreate();
        var adapter = new ScriptedAdapter(() => OnStart(), () => OnDispose());
        Made.Add(adapter);
        return adapter;
    }
}
