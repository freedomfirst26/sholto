using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data;
using Sholto.Data.BeatFx;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>See <see cref="IBeatFxStripViewModel"/>. Every property comes from <see cref="BeatFxChanged"/>, a state event
/// replayed on subscribe; until the first one arrives the strip shows the App's start-up state (Echo, 1/2, level 0.5,
/// both decks, off). Every click is a command stamped with a <c>ui.beatfx.*</c> control id.</summary>
public sealed class BeatFxStripViewModel : IBeatFxStripViewModel, IEventHandler<BeatFxChanged>
{
    private const string Click = "click";
    private const string Drag = "drag";

    // The App's defaults before any touch (plan D9): shown only until the App's first BeatFxChanged replays.
    private BeatFxChanged _state = new("echo", "Echo", 0, 4, 0.5, 0.5, false, BeatFxChannel.Both);

    private readonly ICommandSender _sender;

    public BeatFxStripViewModel(ICommandSender sender, IEventSubscriber subscriber)
    {
        _sender = sender;
        subscriber.Subscribe<BeatFxChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsOn => _state.On;
    public string EffectName => _state.EffectName;

    public string EffectGlyph => _state.EffectId switch
    {
        "echo" => "EffectEchoGlyph",
        "reverb" => "EffectReverbGlyph",
        "flanger" => "EffectFlangerGlyph",
        "filter" => "EffectFilterGlyph",
        _ => string.Empty,
    };

    public string BeatsLabel => _state.Beats.ToBeatLabel();

    public double Level
    {
        get => _state.Level;
        set
        {
            if (value == _state.Level) return;
            _sender.Send(new SetBeatFxLevel(value, From("ui.beatfx.level", Drag)));
        }
    }

    public bool IsDeck1 => _state.Channel == BeatFxChannel.Deck1;
    public bool IsDeck2 => _state.Channel == BeatFxChannel.Deck2;
    public bool IsBoth => _state.Channel == BeatFxChannel.Both;

    public void Toggle() => _sender.Send(new ToggleBeatFx(From("ui.beatfx.toggle", Click)));
    public void SelectPrevious() => _sender.Send(new StepBeatFxSelect(-1, From("ui.beatfx.select.prev", Click)));
    public void SelectNext() => _sender.Send(new StepBeatFxSelect(+1, From("ui.beatfx.select.next", Click)));
    public void Shorter() => _sender.Send(new StepBeatFxBeats(-1, From("ui.beatfx.shorter", Click)));
    public void Longer() => _sender.Send(new StepBeatFxBeats(+1, From("ui.beatfx.longer", Click)));
    public void ChooseDeck1() => ChooseChannel(BeatFxChannel.Deck1);
    public void ChooseDeck2() => ChooseChannel(BeatFxChannel.Deck2);
    public void ChooseBoth() => ChooseChannel(BeatFxChannel.Both);

    public void ChooseChannel(BeatFxChannel channel) =>
        _sender.Send(new SetBeatFxChannel(channel, From("ui.beatfx.channel", Click)));

    void IEventHandler<BeatFxChanged>.Handle(in BeatFxChanged e)
    {
        if (e == _state) return;
        _state = e;
        Notify(nameof(IsOn));
        Notify(nameof(EffectName));
        Notify(nameof(EffectGlyph));
        Notify(nameof(BeatsLabel));
        Notify(nameof(Level));
        Notify(nameof(IsDeck1));
        Notify(nameof(IsDeck2));
        Notify(nameof(IsBoth));
    }

    private Origin From(string controlId, string gesture) => new(InterfaceIds.MainUI, controlId, gesture);

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
