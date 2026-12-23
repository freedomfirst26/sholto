using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.Interface.Controller.Gestures;

public sealed class ControllerInputFactory(ILogFactory logs, bool phraseTransitions = false) : IControllerInputFactory
{
    private const string PlayLogCategory = "Play";

    private readonly ILogFactory _logs = logs;
    private readonly bool _phraseTransitions = phraseTransitions;

    public IControllerInput Create(IControlSurface surface, ICommandSender sender, IAppThread appThread,
        IFrameClock clock)
    {
        var recognizer = new GestureRecognizer(_phraseTransitions);
        var translator = new PlayLoggingGestureCommandTranslator(
            new GestureCommandTranslator(sender, recognizer), recognizer, _logs.Create(PlayLogCategory));
        return new ControllerInput(surface, recognizer, translator, appThread, clock);
    }
}
