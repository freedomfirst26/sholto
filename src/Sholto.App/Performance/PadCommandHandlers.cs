using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.PadEffects;
using Sholto.Data.Stems;
using Sholto.Data.Surface;
using Sholto.App.Decks;
using Sholto.App.Mixer;
using Sholto.Data.Effects;
using Sholto.Music;

namespace Sholto.App.Performance;

/// <summary>Executes the pad commands: the hot-cue pads, beat jump and its size, the stem mute and solo pads, the
/// held pad effects and their length, and the pad-mode presses (which tell <see cref="ICueRouting"/> the new page; the LEDs
/// follow its event). Depends on <see cref="IDecks"/>, <see cref="ICueRouting"/>, <see cref="IDeckHotCues"/>,
/// <see cref="IBeatJumpSize"/> and <see cref="IPadEffectLengths"/>.</summary>
public sealed class PadCommandHandlers(IDecks decks, ICueRouting cueRouting, IDeckHotCues hotCues, IBeatJumpSize beatJumpSize,
    IPadEffectLengths effectLengths) :
    ICommandHandler<ToggleStem>,
    ICommandHandler<HoldEcho>,
    ICommandHandler<HoldRoll>,
    ICommandHandler<HoldCrush>,
    ICommandHandler<HoldTrans>,
    ICommandHandler<HoldPadEffect>,
    ICommandHandler<ChangePadEffectLength>,
    ICommandHandler<SelectPadPage>,
    ICommandHandler<PressHotCue>,
    ICommandHandler<DeleteHotCue>,
    ICommandHandler<UpdateHotCue>,
    ICommandHandler<SetHotCueMode>,
    ICommandHandler<SetHotCueAtPlayhead>,
    ICommandHandler<BeatJump>,
    ICommandHandler<HalveBeatJump>,
    ICommandHandler<DoubleBeatJump>,
    ICommandHandler<SoloStem>
{
    private readonly IDecks _decks = decks;
    private readonly ICueRouting _cueRouting = cueRouting;
    private readonly IDeckHotCues _hotCues = hotCues;
    private readonly IBeatJumpSize _beatJumpSize = beatJumpSize;
    private readonly IPadEffectLengths _effectLengths = effectLengths;

    public void Handle(in ToggleStem command)
    {
        var session = _decks.DeckFor(command.Deck);
        var nextActive = command.Stem switch
        {
            0 => !session.DrumsActive,
            1 => !session.VocalsActive,
            _ => !session.InstrumentalActive,
        };
        SetStem(session, command.Stem, nextActive);
    }

    /// <summary>Solo one stem: only it stays audible. Soloing the stem that is already alone brings all three back.</summary>
    public void Handle(in SoloStem command)
    {
        var session = _decks.DeckFor(command.Deck);
        bool alreadySolo = session.DrumsActive == (command.Stem == 0)
            && session.VocalsActive == (command.Stem == 1)
            && session.InstrumentalActive == (command.Stem == 2);
        for (int stem = 0; stem < 3; stem++)
            SetStem(session, stem, alreadySolo || stem == command.Stem);
    }

    /// <summary>Move the playhead by the command's beats times the deck's BEAT JUMP size, in beats of the track's
    /// own BPM (not the tempo-adjusted one, so a tempo change does not change the jump). Nothing happens on an
    /// unloaded deck or an unknown BPM.</summary>
    public void Handle(in BeatJump command)
    {
        var session = _decks.DeckFor(command.Deck);
        double bpm = session.SourceBpm;
        if (!session.IsLoaded || bpm <= 0) return;
        session.Transport.SeekRelative(new BeatRate(bpm).SecondsFor(command.Beats * _beatJumpSize.ScaleFor(command.Deck)));
    }

    public void Handle(in HalveBeatJump command) => _beatJumpSize.Halve(command.Deck);

    public void Handle(in DoubleBeatJump command) => _beatJumpSize.Double(command.Deck);

    public void Handle(in PressHotCue command) => _hotCues.Press(command.Deck, command.Pad, command.Pressed);

    public void Handle(in DeleteHotCue command) => _hotCues.Delete(command.Deck, command.Pad);

    public void Handle(in UpdateHotCue command) => _hotCues.Update(command.Deck, command.Pad, command.Colour, command.Name);

    public void Handle(in SetHotCueMode command) => _hotCues.SetMode(command.Deck, command.Pad, command.Mode);

    public void Handle(in SetHotCueAtPlayhead command) => _hotCues.SetAtPlayhead(command.Deck, command.Pad);

    private void SetStem(IDeckSession session, int stem, bool active)
    {
        switch (stem)
        {
            case 0: session.DrumsActive = active; break;
            case 1: session.VocalsActive = active; break;
            case 2: session.InstrumentalActive = active; break;
        }
        session.Stems.SetStemGroup(stem, active);
    }

    /// <summary>Echo is a hold, like roll: press turns it on, release turns it off. Turning it off stops feeding
    /// the echo and leaves its tail to ring out (the deck's SetEcho(false)).</summary>
    public void Handle(in HoldEcho command)
    {
        if (command.Pressed) _effectLengths.Select(command.Deck, DeckEffectIds.Echo);
        _decks.DeckFor(command.Deck).EchoActive = command.Pressed;
    }

    /// <summary>Roll is a hold, not a toggle: press engages, release disengages (the deck drives the effect through
    /// the generic SetParam seam and publishes the change).</summary>
    public void Handle(in HoldRoll command)
    {
        if (command.Pressed) _effectLengths.Select(command.Deck, DeckEffectIds.Roll);
        _decks.DeckFor(command.Deck).RollActive = command.Pressed;
    }

    /// <summary>Crush is a hold like roll: press engages the bitcrusher, release disengages (the deck drives the
    /// effect and publishes the change).</summary>
    public void Handle(in HoldCrush command) => _decks.DeckFor(command.Deck).CrushActive = command.Pressed;

    /// <summary>Trans is a hold like roll: press gates the deck on the beat, release opens it again.</summary>
    public void Handle(in HoldTrans command)
    {
        if (command.Pressed) _effectLengths.Select(command.Deck, DeckEffectIds.Trans);
        _decks.DeckFor(command.Deck).TransActive = command.Pressed;
    }

    /// <summary>Reverb, Flanger and Filter sweep (PAD FX1 pads 5 to 7) are holds like trans: press engages the effect and
    /// makes it the one BEAT ◀ ▶ steer, release lets go (the reverb's tail rings out; the others ramp back to dry).</summary>
    public void Handle(in HoldPadEffect command)
    {
        if (command.Pressed) _effectLengths.Select(command.Deck, command.EffectId);
        _decks.DeckFor(command.Deck).SetPadEffectActive(command.EffectId, command.Pressed);
    }

    public void Handle(in ChangePadEffectLength command) => _effectLengths.Step(command.Deck, command.Steps);

    public void Handle(in SelectPadPage command) => _cueRouting.SelectPadPage(command.Deck, command.Page);
}
