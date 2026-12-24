namespace Sholto.App.Transitions;

public interface IDeckAutomationFactory
{
    /// <param name="deck">0 or 1.</param>
    IDeckAutomation Create(int deck);
}
