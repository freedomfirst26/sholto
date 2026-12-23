using Sholto.Data.Messaging;

namespace Sholto.Interface.Keyboard;

public sealed class KeyboardInputFactory(bool phraseTransitions = false) : IKeyboardInputFactory
{
    private readonly bool _phraseTransitions = phraseTransitions;

    public IKeyboardInput Create(IKeyboard keyboard, ICommandSender sender) =>
        new KeyboardInput(keyboard, new KeyboardGestureRecognizer(_phraseTransitions), new KeyboardCommandTranslator(sender));
}
