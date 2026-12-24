using System.ComponentModel;
using System.Globalization;
using Avalonia.Input;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>The transition editor, behind the chip's pencil: how long the transition lasts, and which stems leave the outgoing
/// deck and arrive on the incoming one. It edits a draft of the App's settings; only Apply sends it. From the phrase line on
/// nothing can be changed, and it closes itself when the transition is over.</summary>
public sealed class TransitionEditorViewModel : IModalContent,
    IEventHandler<TransitionSettingsChanged>, IEventHandler<TransitionChanged>, IEventHandler<DeckContentChanged>
{
    // Left to right, as the cards stand.
    private readonly TransitionLength[] _lengths =
        [TransitionLength.Auto, TransitionLength.Four, TransitionLength.Eight, TransitionLength.Sixteen, TransitionLength.ThirtyTwo];

    private readonly ICommandSender _sender;
    private readonly bool[] _hasStems = new bool[2];
    private TransitionSettingsChanged _settings;
    private TransitionLength _length;
    private TransitionStemMove _stemMove;
    private int _autoLengthBars;
    private int _fromDeck;
    private int _toDeck = 1;

    public TransitionEditorViewModel(IEventSubscriber subscriber, ICommandSender sender)
    {
        _sender = sender;
        subscriber.Subscribe<TransitionSettingsChanged>(this);
        subscriber.Subscribe<TransitionChanged>(this);
        subscriber.Subscribe<DeckContentChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public TransitionColumnViewModel Out { get; } = new(isIncoming: false);

    public TransitionColumnViewModel In { get; } = new(isIncoming: true) { IsDeck2 = true };

    public bool IsAuto => _length == TransitionLength.Auto;
    public bool IsFour => _length == TransitionLength.Four;
    public bool IsEight => _length == TransitionLength.Eight;
    public bool IsSixteen => _length == TransitionLength.Sixteen;
    public bool IsThirtyTwo => _length == TransitionLength.ThirtyTwo;

    public bool IsSwitch => _stemMove == TransitionStemMove.Switch;
    public bool IsRide => _stemMove == TransitionStemMove.Ride;

    /// <summary>What Auto gives this transition, under the word: "16 bars". Empty before the App has worked it out.</summary>
    public string AutoBars => _autoLengthBars > 0 ? Number(_autoLengthBars) + " bars" : string.Empty;

    /// <summary>Which stems are missing and what still works; empty when both decks have theirs.</summary>
    public string StemsNote => (_hasStems[_fromDeck], _hasStems[_toDeck]) switch
    {
        (true, true) => string.Empty,
        (false, false) => "Stems are not ready on either deck, so none will move. The start, the markers and the countdown still work.",
        (false, true) => MissingStems(_fromDeck),
        (true, false) => MissingStems(_toDeck),
    };

    /// <summary>False from the phrase line on.</summary>
    public bool IsEditable => _settings.Editable;

    public bool IsOpen { get; private set; }

    public string Eyebrow => "TRANSITION";

    public string Title => "Deck " + Number(_fromDeck + 1) + " → Deck " + Number(_toDeck + 1);

    public string? Subtitle => null;

    public ModalTone Tone => ModalTone.Accent;

    public ModalWidth Width => ModalWidth.Regular;

    public ModalButtons Buttons { get; } = new("Close", "Reset", "Apply");

    public ModalScrimClick ScrimClick => ModalScrimClick.Dismisses;

    public bool CapturesText => false;

    public string KeyHint => "← → length · ↑ ↓ how stems move · Enter applies · Esc closes";

    public bool CanGoBack => IsEditable;

    public bool CanConfirm => IsEditable;

    /// <summary>Open on the App's current settings.</summary>
    public void Open()
    {
        Load(_settings.Current);
        SetOpen(true);
    }

    public void SelectAuto() => Select(TransitionLength.Auto);
    public void SelectFour() => Select(TransitionLength.Four);
    public void SelectEight() => Select(TransitionLength.Eight);
    public void SelectSixteen() => Select(TransitionLength.Sixteen);
    public void SelectThirtyTwo() => Select(TransitionLength.ThirtyTwo);

    public void SelectSwitch() => Select(TransitionStemMove.Switch);
    public void SelectRide() => Select(TransitionStemMove.Ride);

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
        _sender.Send(new ChangeTransitionSettings(new TransitionSettings(_length, _stemMove, Out.Values, In.Values),
            new Origin(InterfaceIds.MainUI, "transition.editor", "apply")));
        SetOpen(false);
    }

    public bool HandleKey(Key key, KeyModifiers modifiers)
    {
        switch (key)
        {
            case Key.Left: Step(-1); return true;
            case Key.Right: Step(1); return true;
            case Key.Up: SelectSwitch(); return true;
            case Key.Down: SelectRide(); return true;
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
            // The countdown changes nothing here.
            if (e.FromDeck == _fromDeck && e.ToDeck == _toDeck && e.AutoLengthBars == _autoLengthBars) return;
            (_fromDeck, _toDeck, _autoLengthBars) = (e.FromDeck, e.ToDeck, e.AutoLengthBars);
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

    private void Step(int by) =>
        Select(_lengths[Math.Clamp(Array.IndexOf(_lengths, _length) + by, 0, _lengths.Length - 1)]);

    private void Select(TransitionLength length)
    {
        if (!IsEditable || length == _length) return;
        _length = length;
        Refresh();
    }

    private void Select(TransitionStemMove stemMove)
    {
        if (!IsEditable || stemMove == _stemMove) return;
        _stemMove = stemMove;
        Refresh();
    }

    private void Load(TransitionSettings settings)
    {
        _length = settings.Length;
        _stemMove = settings.StemMove;
        Out.Load(settings.Out);
        In.Load(settings.In);
        Refresh();
    }

    private void Refresh()
    {
        Out.IsDeck2 = _fromDeck == 1;
        In.IsDeck2 = _toDeck == 1;
        Out.StemsAvailable = _hasStems[_fromDeck];
        In.StemsAvailable = _hasStems[_toDeck];
        Out.IsEnabled = In.IsEnabled = IsEditable;
        Out.StemMove = In.StemMove = _stemMove;
        foreach (var name in _names) Notify(name);
    }

    private readonly string[] _names =
    [
        nameof(Title), nameof(IsAuto), nameof(IsFour), nameof(IsEight), nameof(IsSixteen), nameof(IsThirtyTwo), nameof(AutoBars),
        nameof(IsSwitch), nameof(IsRide), nameof(StemsNote), nameof(IsEditable), nameof(CanGoBack), nameof(CanConfirm),
    ];

    private void SetOpen(bool open)
    {
        if (IsOpen == open) return;
        IsOpen = open;
        Notify(nameof(IsOpen));
    }

    private string MissingStems(int deck) =>
        "Deck " + Number(deck + 1) + "'s stems are not ready, so they will not move. The start, the markers and the countdown still work.";

    private string Number(int n) => n.ToString(CultureInfo.InvariantCulture);

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
