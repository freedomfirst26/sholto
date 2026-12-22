using Microsoft.Extensions.Options;
using Sholto.App.Audio.BeatFx;
using Sholto.App.BeatFx;
using Sholto.App.Decks;
using Sholto.Data.BeatFx;
using Sholto.Data.Messaging;

namespace Sholto.App.Tests.BeatFx;

/// <summary>Two real deck sessions whose effects record every write, a Beat FX unit driving them, and a recorder of
/// <see cref="BeatFxChanged"/>.</summary>
internal sealed class BeatFxRig
{
    public BeatFxRig()
    {
        var rig1 = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create(), effects: Deck1));
        var rig2 = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create(), effects: Deck2));
        Bus = rig1.Bus;
        Decks = new DeckPair(rig1.Session, rig2.Session);
        Bus.Subscribe(Changes);
        Unit = new BeatFxUnit(Decks, Bus, Catalog, Options.Create(new BeatFxOptions()), Focus);
    }

    public RecordingDeckEffects Deck1 { get; } = new();

    public RecordingDeckEffects Deck2 { get; } = new();

    public DataBus Bus { get; }

    public DeckPair Decks { get; }

    public BeatFxCatalog Catalog { get; } = new();

    public BeatArrowFocus Focus { get; } = new();

    public BeatFxUnit Unit { get; }

    public RecordingHandler<BeatFxChanged> Changes { get; } = new();

    public double Enabled(RecordingDeckEffects deck) => deck[BeatFxParamIds.EffectId, BeatFxParamIds.Enabled];
}
