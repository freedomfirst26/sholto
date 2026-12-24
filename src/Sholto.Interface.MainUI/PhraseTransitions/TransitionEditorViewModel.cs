using System.ComponentModel;
using System.Globalization;
using Avalonia.Input;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls.Knob;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>The transition editor, behind the chip's pencil: Blend or Cut, and what each deck keeps during a blend. It
/// edits a draft of the App's settings; only Apply sends it. From the phrase line on nothing can be changed, and it
/// closes itself when the transition is over.</summary>
public sealed class TransitionEditorViewModel : IModalContent,
    IEventHandler<TransitionSettingsChanged>, IEventHandler<TransitionChanged>, IEventHandler<DeckContentChanged>
{
    private readonly ICommandSender _sender;
    private readonly bool[] _hasStems = new bool[2];
    private TransitionSettingsChanged _settings;
    private TransitionShape _shape;
    private int _fromDeck;
    private int _toDeck = 1;

    public TransitionEditorViewModel(IEventSubscriber subscriber, ICommandSender sender, IKnobScaleFactory scales)
    {
        _sender = sender;
        Out = new TransitionColumnViewModel(scales.TransitionLevel(), isIncoming: false);
        In = new TransitionColumnViewModel(scales.TransitionLevel(), isIncoming: true) { IsDeck2 = true };
        subscriber.Subscribe<TransitionSettingsChanged>(this);
        subscriber.Subscribe<TransitionChanged>(this);
        subscriber.Subscribe<DeckContentChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public TransitionColumnViewModel Out { get; }

    public TransitionColumnViewModel In { get; }

    public bool IsBlend => _shape == TransitionShape.Blend;

    public bool IsCut => _shape == TransitionShape.Cut;

    /// <summary>False from the phrase line on.</summary>
    public bool IsEditable => _settings.Editable;

    public bool IsOpen { get; private set; }

    public string Eyebrow => "TRANSITION";

    public string Title => "Deck " + Number(_fromDeck) + " → Deck " + Number(_toDeck);

    public string? Subtitle => null;

    public ModalTone Tone => ModalTone.Accent;

    public ModalWidth Width => ModalWidth.Regular;

    public ModalButtons Buttons { get; } = new("Close", "Reset", "Apply");

    public ModalScrimClick ScrimClick => ModalScrimClick.Dismisses;

    public bool CapturesText => false;

    public string KeyHint => "← → Blend or Cut · drag or scroll a knob · Enter applies · Esc closes";

    public bool CanGoBack => IsEditable;

    public bool CanConfirm => IsEditable;

    /// <summary>Open on the App's current settings.</summary>
    public void Open()
    {
        Load(_settings.Current);
        SetOpen(true);
    }

    public void SelectBlend() => Select(TransitionShape.Blend);

    public void SelectCut() => Select(TransitionShape.Cut);

    public void Dismiss() => SetOpen(false);

    /// <summary>Reset: the defaults into the draft, nothing sent.</summary>
    public void Back()
    {
        if (CanGoBack) Load(_settings.Defaults);
    }

    /// <summary>Apply: send the draft and close.</summary>
    public void Confirm()
    {
        if (!CanConfirm) return;
        _sender.Send(new ChangeTransitionSettings(new TransitionSettings(_shape, Out.Values, In.Values),
            new Origin(InterfaceIds.MainUI, "transition.editor", "apply")));
        SetOpen(false);
    }

    public bool HandleKey(Key key, KeyModifiers modifiers)
    {
        switch (key)
        {
            case Key.Left: case Key.Up: SelectBlend(); return true;
            case Key.Right: case Key.Down: SelectCut(); return true;
            default: return false;
        }
    }

    void IEventHandler<TransitionSettingsChanged>.Handle(in TransitionSettingsChanged e)
    {
        _settings = e;
        Refresh();
    }

    void IEventHandler<TransitionChanged>.Handle(in TransitionChanged e)
    {
        if (e.Stage is TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running)
        {
            if (e.FromDeck == _fromDeck && e.ToDeck == _toDeck) return;   // the countdown: nothing here shows it
            (_fromDeck, _toDeck) = (e.FromDeck, e.ToDeck);
            Refresh();
            return;
        }
        SetOpen(false);
    }

    void IEventHandler<DeckContentChanged>.Handle(in DeckContentChanged e)
    {
        if (e.Deck is not (0 or 1)) return;
        _hasStems[e.Deck] = e.Analysis is { HasStems: true };
        Refresh();
    }

    private void Select(TransitionShape shape)
    {
        if (!IsEditable || shape == _shape) return;
        _shape = shape;
        Refresh();
    }

    private void Load(TransitionSettings settings)
    {
        _shape = settings.Shape;
        Out.Load(settings.Out, _settings.Defaults.Out);
        In.Load(settings.In, _settings.Defaults.In);
        Refresh();
    }

    private void Refresh()
    {
        Out.IsDeck2 = _fromDeck == 1;
        In.IsDeck2 = _toDeck == 1;
        Out.StemsAvailable = _hasStems[_fromDeck];
        In.StemsAvailable = _hasStems[_toDeck];
        Out.IsEnabled = In.IsEnabled = IsEditable && IsBlend;
        foreach (var name in _names) Notify(name);
    }

    private readonly string[] _names =
        [nameof(Title), nameof(IsBlend), nameof(IsCut), nameof(IsEditable), nameof(CanGoBack), nameof(CanConfirm)];

    private void SetOpen(bool open)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        Notify(nameof(IsOpen));
    }

    private string Number(int deck) => (deck + 1).ToString(CultureInfo.InvariantCulture);

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
