using Sholto.Data;

namespace Sholto.Interface.Controller.Gestures;

public sealed class ControllerInputFactory(bool phraseTransitions = false) : IControllerInputFactory
{
    private readonly bool _phraseTransitions = phraseTransitions;

    public IControllerInput Create(IControlSurface surface, ICommandSender sender, IAppThread appThread,
        IFrameClock clock)
    {
        var recognizer = new GestureRecognizer(_phraseTransitions);
        return new ControllerInput(surface, recognizer, new GestureCommandTranslator(sender, recognizer),
            appThread, clock);
    }
}
