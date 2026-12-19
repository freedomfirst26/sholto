namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>Builds the transition chip's view model, subscribed to the bus.</summary>
public interface ITransitionChipViewModelFactory
{
    ITransitionChipViewModel Create();
}
