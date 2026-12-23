using Sholto.Interface.Mcp;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>An adapter that opens nothing and counts what is asked of it.</summary>
internal sealed class ScriptedAdapter(Func<string?> start, Action dispose) : IMcpAdapter
{
    private readonly Func<string?> _start = start;
    private readonly Action _dispose = dispose;

    public int Starts { get; private set; }

    public int Disposals { get; private set; }

    public string? Start()
    {
        Starts++;
        return _start();
    }

    public void Dispose()
    {
        Disposals++;
        _dispose();
    }
}
