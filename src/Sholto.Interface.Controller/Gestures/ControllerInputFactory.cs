using Sholto.Data;

namespace Sholto.Interface.Controller.Gestures;

public sealed class ControllerInputFactory(ILogFactory logs) : IControllerInputFactory
{
    private readonly ILogFactory _logs = logs;

    public IControllerInput Create(IControlSurface surface, ICommandSender sender, IAppThread appThread,
        IFrameClock clock)
    {
        var recognizer = new GestureRecognizer();
        return new ControllerInput(surface, recognizer, new GestureCommandTranslator(sender, recognizer, _logs.Create("Play")),
            appThread, clock);
    }
}
