using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Mappings.DdjFlx4;

namespace Sholto.Interface.Controller.Tests.Pipeline;

/// <summary>The whole DDJ-FLX4 input: mapping, recognizer and translator, ending in a recording command sender.</summary>
internal sealed class Flx4PipelineRig
{
    private readonly DateTime _now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private readonly RecordingCommandSender _sender = new();
    private readonly GestureCommandTranslator _translator;

    public Flx4PipelineRig() =>
        _translator = new GestureCommandTranslator(_sender, Recognizer, new RecordingLogFactory().Create("Controller"));

    public DdjFlx4Mapping Mapping { get; } = new();

    public GestureRecognizer Recognizer { get; } = new(phraseTransitions: true);

    public ControllerEvent? Down(int channel, int key) => Mapping.Translate(new NoteEvent(channel, key, 127, IsDown: true));

    public ControllerEvent? Up(int channel, int key) => Mapping.Translate(new NoteEvent(channel, key, 0, IsDown: false));

    /// <summary>Sends a note through the whole input and returns the commands it sent.</summary>
    public IReadOnlyList<object> Send(int channel, int key, bool down = true) =>
        (down ? Down(channel, key) : Up(channel, key)) is { } evt ? Run(evt).Commands : [];

    /// <summary>Sends an already mapped event through the recognizer and the translator.</summary>
    public (Gesture? Gesture, IReadOnlyList<object> Commands) Run(ControllerEvent evt)
    {
        _sender.Sent.Clear();
        var gesture = Recognizer.Recognize(evt, _now);
        if (gesture is { } recognized) _translator.Translate(recognized);
        return (gesture, [.. _sender.Sent]);
    }
}
