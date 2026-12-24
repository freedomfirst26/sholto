using Sholto.Data.Analysis;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls.Knob;
using Sholto.Interface.MainUI.PhraseTransitions;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>A transition editor on a real bus, with the App's settings and a transition from deck 1 to deck 2 queued.</summary>
internal sealed class TransitionEditorRig
{
    public TransitionEditorRig()
    {
        Open = new TransitionDeckSettings(true, true, true, 1, 1, 1);
        Defaults = new TransitionSettings(TransitionShape.Blend, Open, Open with { Low = 0 });
        Bus.Register<ChangeTransitionSettings>(Applied);
        PublishSettings(Defaults);
        PublishStage(TransitionStage.Armed);
        Editor = new TransitionEditorViewModelFactory(Bus, Bus, new KnobScaleFactory()).Create();
    }

    public DataBus Bus { get; } = new(new ThrowingFailureSink());

    public F9RecordingCommandHandler<ChangeTransitionSettings> Applied { get; } = new();

    public TransitionDeckSettings Open { get; }

    public TransitionSettings Defaults { get; }

    public TransitionEditorViewModel Editor { get; }

    public void PublishSettings(TransitionSettings current, bool editable = true) =>
        Bus.Publish(new TransitionSettingsChanged(current, Defaults, editable));

    public void PublishStage(TransitionStage stage, int fromDeck = 0) =>
        Bus.Publish(new TransitionChanged(stage, fromDeck, 1 - fromDeck, 16, 32, 8, 6, 0, true, TransitionRefusal.None));

    public void PublishStems(int deck, bool ready) =>
        Bus.Publish(new DeckContentChanged(deck, null, DeckLoadState.Loaded, true,
            new DeckAnalysis(null, 124, [], [], null, ready, null)));
}
