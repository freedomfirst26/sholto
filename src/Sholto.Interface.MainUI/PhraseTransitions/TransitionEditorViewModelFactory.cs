using Sholto.Data.Messaging;
using Sholto.Interface.MainUI.Controls.Knob;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>See <see cref="ITransitionEditorViewModelFactory"/>.</summary>
public sealed class TransitionEditorViewModelFactory(IEventSubscriber subscriber, ICommandSender sender, IKnobScaleFactory scales)
    : ITransitionEditorViewModelFactory
{
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly ICommandSender _sender = sender;
    private readonly IKnobScaleFactory _scales = scales;

    public TransitionEditorViewModel Create() => new(_subscriber, _sender, _scales);
}
