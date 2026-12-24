using Sholto.Data.Analysis;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.PhraseTransitions;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>A transition editor on a real bus, with the App's settings and a transition from deck 1 to deck 2 queued.</summary>
internal sealed class TransitionEditorRig
{
    public TransitionEditorRig()
    {
        Every = new TransitionDeckSettings(true, true, true);
        Defaults = new TransitionSettings(TransitionLength.Auto, TransitionStemMove.Switch, Every, Every);
        Bus.Register<ChangeTransitionSettings>(Applied);
        PublishSettings(Defaults);
        PublishStage(TransitionStage.Armed);
        Editor = new TransitionEditorViewModelFactory(Bus, Bus).Create();
    }

    public DataBus Bus { get; } = new(new ThrowingFailureSink());

    public F9RecordingCommandHandler<ChangeTransitionSettings> Applied { get; } = new();

    public TransitionDeckSettings Every { get; }

    public TransitionSettings Defaults { get; }

    public TransitionEditorViewModel Editor { get; }

    public void PublishSettings(TransitionSettings current, bool editable = true) =>
        Bus.Publish(new TransitionSettingsChanged(current, Defaults, editable));

    public void PublishStage(TransitionStage stage, int fromDeck = 0) =>
        Bus.Publish(new TransitionChanged(stage, fromDeck, 1 - fromDeck, 16, 32, 16, 6, 0, true, TransitionRefusal.None, AutoLengthBars: 16));

    public void PublishStems(int deck, bool ready) =>
        Bus.Publish(new DeckContentChanged(deck, null, DeckLoadState.Loaded, true,
            new DeckAnalysis(null, 124, [], [], null, ready, null)));
}
