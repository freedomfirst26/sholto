namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>Builds the transition editor's view model, subscribed to the bus.</summary>
public interface ITransitionEditorViewModelFactory
{
    TransitionEditorViewModel Create();
}
