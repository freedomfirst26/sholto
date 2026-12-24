using Sholto.App.Lifecycle;
using Sholto.App.Settings;
using Sholto.Data.Assistant;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Host.AssistantAccess;
using Sholto.Interface.Mcp;
using Sholto.TestSupport.Diagnostics;
using Sholto.TestSupport.Timing;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>The switch on a real bus, over the given adapters and one saved setting.</summary>
internal sealed class SwitchRig : IDisposable
{
    public SwitchRig(IMcpAdapterFactory adapters, string? saved = null, bool settingsJson = true, IAppThread? appThread = null)
    {
        Saved = new SavedSetting(SettingsKeys.AssistantAccess, saved);
        Switch = new AssistantAccessSwitch(adapters, Saved,
            new PersistedSwitch(new PersistedChoice(Saved, appThread ?? AppThread, Logs.Create("AssistantAccess"))),
            settingsJson, Bus, Logs.Create("AssistantAccess"));
        Bus.Register(Switch);
        Bus.Subscribe(States);
    }

    /// <summary>Used unless a rig is given another; what is posted waits for the test to drain it.</summary>
    public QueuedAppThread AppThread { get; } = new();

    public DataBus Bus { get; } = new(new ThrowingFailureSink());

    public RecordingLogFactory Logs { get; } = new();

    public SavedSetting Saved { get; }

    public AssistantAccessSwitch Switch { get; }

    public RecordingHandler<AssistantAccessChanged> States { get; } = new();

    public AssistantAccessChanged State => States.Received[^1];

    public void Turn(bool on) => Bus.Send(new SetAssistantAccess(on, new Origin("test", "settings", "flick")));

    public async Task SavedAsync(string value)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        while (Saved.Value != value) await Task.Delay(5, limit.Token);
    }

    public void Dispose() => Switch.Dispose();
}
