using System.ComponentModel;
using Avalonia.Input;
using Sholto.Data.Assistant;
using Sholto.Data.Health;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.PadEffects;
using Sholto.Data.Surface;
using Sholto.Interface.MainUI.Controls.Knob;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The Settings overlay (Settings ▸ Settings…): the platter-feel knobs, the AI assistant switch and the sound
/// engine switch. Whether it is
/// open is presentation state; the values are the App's, and this only mirrors them. A change applies live and is saved
/// by the App; there is no Apply/Cancel. The sound engine is the one choice that waits for the next start.</summary>
/// <remarks>Follows <see cref="BackspinTimeChanged"/>, <see cref="BackspinDistanceChanged"/> and
/// <see cref="AssistantAccessChanged"/>, <see cref="SoundEngineChanged"/> and <see cref="AudioEngineNotice"/> (state events, so the current values arrive on subscribe). A user change is snapped
/// and clamped by the knob's scale, shown at once and sent as <see cref="SetBackspinTime"/> /
/// <see cref="SetBackspinDistance"/> / <see cref="SetAssistantAccess"/>; the App's echo then matches it and changes
/// nothing.</remarks>
public sealed class SettingsViewModel : IEventHandler<BackspinTimeChanged>,
    IEventHandler<BackspinDistanceChanged>, IEventHandler<AssistantAccessChanged>, IEventHandler<SoundEngineChanged>,
    IEventHandler<AudioEngineNotice>, INotifyPropertyChanged, IModalContent
{
    // Where the keys are: the two knobs, then the two switches.
    private const int AssistantStop = 2;
    private const int EngineStop = 3;
    private bool _isOpen;
    private readonly ICommandSender _sender;
    private readonly Origin _assistantOrigin = new(InterfaceIds.MainUI, "settings.assistant", "flip");
    private KnobSettingViewModel? _activeKnob;
    private bool _assistantOn;
    private string? _assistantProblem;
    private readonly Origin _engineOrigin = new(InterfaceIds.MainUI, "settings.sound-engine", "flip");
    private SoundEngineChanged? _engine;
    private string? _engineNotice;
    private int _stop;

    public SettingsViewModel(IEventSubscriber subscriber, ICommandSender sender, IKnobScaleFactory scales)
    {
        _sender = sender;
        var timeOrigin = new Origin(InterfaceIds.MainUI, "settings.backspin-time", "turn");
        var distanceOrigin = new Origin(InterfaceIds.MainUI, "settings.backspin-distance", "turn");
        Time = new KnobSettingViewModel(scales.BackspinTime(), SetBackspinTime.Default, "0.00", " s",
            v => sender.Send(new SetBackspinTime(v, timeOrigin)));
        Distance = new KnobSettingViewModel(scales.BackspinDistance(), SetBackspinDistance.Default, "0.0#", " beats",
            v => sender.Send(new SetBackspinDistance(v, distanceOrigin)));
        _activeKnob = Time;
        Time.IsActive = true;
        subscriber.Subscribe<BackspinTimeChanged>(this);
        subscriber.Subscribe<BackspinDistanceChanged>(this);
        subscriber.Subscribe<AssistantAccessChanged>(this);
        subscriber.Subscribe<SoundEngineChanged>(this);
        subscriber.Subscribe<AudioEngineNotice>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsOpen
    {
        get => _isOpen;
        private set
        {
            if (_isOpen == value) return;
            _isOpen = value;
            Notify(nameof(IsOpen));
        }
    }

    public void Open() => IsOpen = true;

    public void Close() => IsOpen = false;

    public string Eyebrow => "SETTINGS";

    public ModalTone Tone => ModalTone.Accent;

    public string Title => "Platter feel, AI assistant and sound engine";

    public string? Subtitle => "Changes are remembered. All but the sound engine apply straight away.";

    public string KeyHint =>
        "Drag or scroll a knob · Tab moves on · ← → step · Home / End · double-click = default · Space flips the switch · Esc closes";

    public ModalWidth Width => ModalWidth.Regular;

    public ModalButtons Buttons { get; } = new("Close", null, null);

    public ModalScrimClick ScrimClick => ModalScrimClick.Dismisses;

    public bool CapturesText => false;

    public bool CanGoBack => false;

    public bool CanConfirm => false;

    public void Dismiss() => Close();

    public void Back() { }

    public void Confirm() { }

    /// <summary>Tab goes backspin time, backspin distance, AI assistant switch, sound engine switch (skipped while it cannot
    /// be moved), and Shift+Tab goes back. On a knob ← ↓ step it down, → ↑ step it up, Home / End jump it to its ends; on a
    /// switch Space or Enter flips it and those keys do nothing. Esc is the router's.</summary>
    public bool HandleKey(Key key, KeyModifiers modifiers)
    {
        switch (key)
        {
            case Key.Tab: MoveOn(modifiers.HasFlag(KeyModifiers.Shift)); return true;
            case Key.Left: case Key.Down: _activeKnob?.Step(-1); return true;
            case Key.Right: case Key.Up: _activeKnob?.Step(+1); return true;
            case Key.Home: _activeKnob?.ToEdge(false); return true;
            case Key.End: _activeKnob?.ToEdge(true); return true;
            case Key.Space or Key.Enter when IsAssistantActive: AssistantOn = !AssistantOn; return true;
            case Key.Space or Key.Enter when IsRustEngineActive: RustEngineOn = !RustEngineOn; return true;
            default: return false;
        }
    }

    private void MoveOn(bool back)
    {
        var stops = CanChooseEngine ? EngineStop + 1 : AssistantStop + 1;
        MoveTo((_stop + (back ? stops - 1 : 1)) % stops);
    }

    private void MoveTo(int stop)
    {
        _stop = stop;
        ActiveKnob = stop switch { 0 => Time, 1 => Distance, _ => null };
        Notify(nameof(IsAssistantActive));
        Notify(nameof(IsRustEngineActive));
    }

    /// <summary>The sound engine switch: the choice for the next start. Setting it shows it at once and sends the command.</summary>
    public bool RustEngineOn
    {
        get => _engine?.RustChosen ?? false;
        set
        {
            if (_engine is not { SetByVariable: false } engine || engine.RustChosen == value) return;
            ShowEngine(engine with { RustChosen = value });
            _sender.Send(new SetRustSoundEngine(value, _engineOrigin));
        }
    }

    /// <summary>The App has said where the engine stands, and no variable overrides the switch.</summary>
    public bool CanChooseEngine => _engine is { SetByVariable: false };

    public bool IsEngineSetByVariable => _engine is { SetByVariable: true };

    /// <summary>The engine this run really plays through, or empty before the App has said.</summary>
    public string PlayingEngineText => _engine switch
    {
        null => "",
        { RustPlaying: true } => "Playing now: the Rust sound engine.",
        _ => "Playing now: Sholto's usual sound engine.",
    };

    /// <summary>What the DJ should know about the sound engine, or null.</summary>
    public string? EngineNotice => _engineNotice;

    public bool HasEngineNotice => _engineNotice is not null;

    /// <summary>The keys move the sound engine switch.</summary>
    public bool IsRustEngineActive => _stop == EngineStop;

    /// <summary>The AI assistant switch. Setting it shows it at once and sends the command.</summary>
    public bool AssistantOn
    {
        get => _assistantOn;
        set
        {
            if (_assistantOn == value) return;
            ShowAssistant(value, null);
            _sender.Send(new SetAssistantAccess(value, _assistantOrigin));
        }
    }

    /// <summary>Why no assistant can connect although the switch is on, or null.</summary>
    public string? AssistantProblem => _assistantProblem;

    public bool HasAssistantProblem => _assistantProblem is not null;

    /// <summary>The keys move the AI assistant switch.</summary>
    public bool IsAssistantActive => _stop == AssistantStop;

    public KnobSettingViewModel Time { get; }

    public KnobSettingViewModel Distance { get; }

    /// <summary>The knob the keys move; null while they are on a switch.</summary>
    public KnobSettingViewModel? ActiveKnob
    {
        get => _activeKnob;
        private set
        {
            if (ReferenceEquals(_activeKnob, value)) return;
            if (_activeKnob is { } before) before.IsActive = false;
            _activeKnob = value;
            if (value is not null) value.IsActive = true;
            Notify(nameof(ActiveKnob));
        }
    }

    /// <summary>The App's value: shown, never sent back.</summary>
    public void Handle(in BackspinTimeChanged e) => Time.Show(e.Seconds);

    public void Handle(in BackspinDistanceChanged e) => Distance.Show(e.Beats);

    public void Handle(in AssistantAccessChanged e) => ShowAssistant(e.On, e.Problem);

    public void Handle(in SoundEngineChanged e) => ShowEngine(e);

    public void Handle(in AudioEngineNotice e)
    {
        _engineNotice = e.Message;
        Notify(nameof(EngineNotice));
        Notify(nameof(HasEngineNotice));
    }

    private void ShowEngine(SoundEngineChanged engine)
    {
        _engine = engine;
        Notify(nameof(RustEngineOn));
        Notify(nameof(CanChooseEngine));
        Notify(nameof(IsEngineSetByVariable));
        Notify(nameof(PlayingEngineText));
    }

    private void ShowAssistant(bool on, string? problem)
    {
        _assistantOn = on;
        _assistantProblem = problem;
        Notify(nameof(AssistantOn));
        Notify(nameof(AssistantProblem));
        Notify(nameof(HasAssistantProblem));
    }

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
