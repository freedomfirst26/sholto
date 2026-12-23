using Sholto.App.Lifecycle;
using Sholto.App.Settings;
using Sholto.Data.Assistant;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp;

namespace Sholto.Host.AssistantAccess;

/// <summary>See <see cref="IAssistantAccessSwitch"/>. The choice is <see cref="SettingsKeys.AssistantAccess"/>; until the
/// switch has been used it is <paramref name="startsOn"/> (<c>Features.Mcp</c> in settings.json), and starting saves
/// nothing. No fault of the adapter leaves this class: it is logged and shown as the event's problem.</summary>
public sealed class AssistantAccessSwitch(IMcpAdapterFactory adapters, ILibraryDatabase database, IPersistedSwitch saved,
    bool startsOn, IEventPublisher publisher, ILog log) : IAssistantAccessSwitch
{
    private const string Broken = "Something went wrong while opening the connection. Sholto's log says what.";

    private readonly IMcpAdapterFactory _adapters = adapters;
    private readonly ILibraryDatabase _database = database;
    private readonly IPersistedSwitch _saved = saved;
    private readonly bool _startsOn = startsOn;
    private readonly IEventPublisher _publisher = publisher;
    private readonly ILog _log = log;
    private IMcpAdapter? _adapter;
    private bool _running;
    private bool _on;
    private string? _problem;

    public void Start()
    {
        _running = true;
        Apply(_database.PeekSetting(SettingsKeys.AssistantAccess) switch
        {
            "1" => true,
            "0" => false,
            _ => _startsOn,
        });
        // The peek answers nothing when it cannot read the database; once that is open, the saved choice still counts.
        _saved.Restore(on =>
        {
            if (_running && on != _on) Apply(on);
        });
    }

    public void Handle(in SetAssistantAccess command)
    {
        if (!_running || (command.On == _on && _problem is null)) return;
        Apply(command.On);
        _saved.Save(command.On);
    }

    public void Dispose()
    {
        _running = false;
        Close();
    }

    private void Apply(bool on)
    {
        Close();
        _on = on;
        _problem = on ? Open() : null;
        _publisher.Publish(new AssistantAccessChanged(_on, _problem));
    }

    /// <summary>Why nothing listens, or null.</summary>
    private string? Open()
    {
        string? problem;
        try
        {
            _adapter = _adapters.Create();
            problem = _adapter.Start();
        }
        catch (Exception ex)
        {
            _log.Error($"the AI assistant connection failed to start: {ex}");
            problem = Broken;
        }

        if (problem is not null) Close();
        return problem;
    }

    private void Close()
    {
        if (_adapter is not { } adapter) return;
        _adapter = null;
        try { adapter.Dispose(); }
        catch (Exception ex) { _log.Error($"the AI assistant connection did not close cleanly: {ex}"); }
    }
}
