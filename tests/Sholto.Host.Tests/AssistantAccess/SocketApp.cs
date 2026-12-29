using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp;
using Sholto.Interface.Mcp.Tests.EndToEnd;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>One Sholto as far as the switch goes: the real switch over the real adapter, on its own app thread, listening
/// at the path it is given (always one in a temp folder).</summary>
internal sealed class SocketApp : IDisposable
{
    private readonly ManualFrameClock _clock = new();
    private readonly PumpedAppThread _appThread;

    public SocketApp(string socketPath, string? saved = null, bool settingsJson = true)
    {
        _appThread = new PumpedAppThread(_clock);
        Rig = new SwitchRig(new LateAdapterFactory(() => new McpAdapterFactory(Rig!.Bus, Rig.Bus, Rig.Bus, _appThread, _clock,
            Options.Create(new McpOptions { SocketPath = socketPath }), Rig.Logs, TimeProvider.System, phraseTransitions: false, setLists: false, screenshots: false)),
            saved, settingsJson, _appThread);
        _appThread.Run(Rig.Switch.Start);
    }

    public SwitchRig Rig { get; }

    public void Turn(bool on) => _appThread.Run(() => Rig.Turn(on));

    /// <summary>Handles a command on this app's bus.</summary>
    public void Register<T>(ICommandHandler<T> handler) where T : struct, ICommand => _appThread.Run(() => Rig.Bus.Register(handler));

    public void Publish<T>(T e) where T : struct, IEvent => _appThread.Run(() => Rig.Bus.Publish(in e));

    public void Dispose()
    {
        _appThread.Run(Rig.Dispose);
        _appThread.Dispose();
    }
}
