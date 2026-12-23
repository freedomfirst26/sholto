using Sholto.Interface.Mcp;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>A factory made on first use, because the rig that owns the bus is built with it.</summary>
internal sealed class LateAdapterFactory(Func<IMcpAdapterFactory> make) : IMcpAdapterFactory
{
    private readonly Func<IMcpAdapterFactory> _make = make;

    public IMcpAdapter Create() => _make().Create();
}
