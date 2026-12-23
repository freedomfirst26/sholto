using Sholto.App;
using Sholto.App.Audio.Dropouts;
using Sholto.App.Lifecycle;
using Sholto.App.Mixer;
using Sholto.App.Recording;
using Sholto.App.SystemResources;
using Sholto.Host.AssistantAccess;
using Sholto.Interface.MainUI.Lifecycle;
using Sholto.Interface.MainUI.Theming;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

using Sholto.Interface.MainUI;
using Sholto.Host.Configuration;

namespace Sholto.Host.Stacks;

/// <summary>
/// The composed object graph <see cref="App"/> is handed: entities, the pre-built
/// plain-.NET leaves, options, and the factories App uses once Avalonia is up.
/// </summary>
public sealed class AppStack(
    ISholtoEntities entities, ILiveEntitySeeds seeds, SholtoStack stack, SholtoOptions options,
    ICoreFactory coreFactory, IAppLifecycleFactory lifecycleFactory, ILifecyclePromptsFactory promptsFactory,
    IThemeStackFactory themeStackFactory, IControllerStackFactory controllerStackFactory,
    IInputStackFactory inputStackFactory, IMasterCueOutput masterCueOutput, IMixRecording mixRecording,
    IResourceMonitor resourceMonitor, IPipeWireXrunMonitor xrunMonitor, IFrameClock frameClock, IAppThread appThread, ICommandSender sender, ITrayFactory trayFactory,
    IAssistantAccessSwitch assistantAccess, ILogFactory logs)
{
    public ISholtoEntities Entities { get; } = entities;
    public ILiveEntitySeeds Seeds { get; } = seeds;
    public SholtoStack Stack { get; } = stack;
    public SholtoOptions Options { get; } = options;
    public ICoreFactory CoreFactory { get; } = coreFactory;
    public IAppLifecycleFactory LifecycleFactory { get; } = lifecycleFactory;
    public ILifecyclePromptsFactory PromptsFactory { get; } = promptsFactory;
    public IThemeStackFactory ThemeStackFactory { get; } = themeStackFactory;
    public IControllerStackFactory ControllerStackFactory { get; } = controllerStackFactory;
    public IInputStackFactory InputStackFactory { get; } = inputStackFactory;
    public IMasterCueOutput MasterCueOutput { get; } = masterCueOutput;
    /// <summary>The mix recording, for the root to finalise its file at quit.</summary>
    public IMixRecording MixRecording { get; } = mixRecording;
    /// <summary>The CPU/memory watcher behind the resources dot; the root starts it once the window exists.</summary>
    public IResourceMonitor ResourceMonitor { get; } = resourceMonitor;
    /// <summary>Watches PipeWire's xruns for the dropout indicator; the root starts it with the window.</summary>
    public IPipeWireXrunMonitor XrunMonitor { get; } = xrunMonitor;
    public IFrameClock FrameClock { get; } = frameClock;
    public IAppThread AppThread { get; } = appThread;
    /// <summary>The bus's command side, for the root's own reports (the controller's connection state).</summary>
    public ICommandSender Sender { get; } = sender;
    public ITrayFactory TrayFactory { get; } = trayFactory;
    /// <summary>The AI assistant switch, which owns the MCP adapter. Nothing listens until the root starts it.</summary>
    public IAssistantAccessSwitch AssistantAccess { get; } = assistantAccess;
    /// <summary>The app's one console log factory, for the root's own lines.</summary>
    public ILogFactory Logs { get; } = logs;
}
