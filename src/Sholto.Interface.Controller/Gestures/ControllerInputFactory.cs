using Sholto.Data;

namespace Sholto.Interface.Controller.Gestures;

public sealed class ControllerInputFactory(ILogFactory logs, bool phraseTransitions = false) : IControllerInputFactory
{
    private readonly ILogFactory _logs = logs;
    private readonly bool _phraseTransitions = phraseTransitions;

    public IControllerInput Create(IControlSurface surface, ICommandSender sender, IAppThread appThread,
        IFrameClock clock)
    {
        var recognizer = new GestureRecognizer(_phraseTransitions);
        return new ControllerInput(surface, recognizer, new GestureCommandTranslator(sender, recognizer, _logs.Create("Play")),
            appThread, clock);
    }
}
