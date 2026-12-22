using Sholto.Data.Logging;

namespace Sholto.Interface.Controller.Gestures;

internal sealed class PlayLoggingGestureCommandTranslator(IGestureCommandTranslator inner, IGestureRecognizer recognizer, ILog log)
    : IGestureCommandTranslator
{
    private const string PlayMeaning = "play";
    private const string QueueMeaning = "queue";

    private readonly IGestureCommandTranslator _inner = inner;
    private readonly IGestureRecognizer _recognizer = recognizer;
    private readonly ILog _log = log;

    public void Translate(in Gesture gesture)
    {
        if (gesture.Id == GestureIds.PlayPress) LogPlay(gesture.Deck, PlayMeaning);
        else if (gesture.Id == GestureIds.PlayQueue) LogPlay(gesture.Deck, QueueMeaning);
        _inner.Translate(gesture);
    }

    /// <summary>One line per PLAY press with both decks' SHIFT state: it names a cross-deck chord at a glance.</summary>
    private void LogPlay(int deck, string meaning) =>
        _log.Write(LogLevel.Info,
            $"deck {deck + 1} via controller → {meaning} (shift held: d1={YesNo(_recognizer.IsShiftHeld(0))} d2={YesNo(_recognizer.IsShiftHeld(1))})");

    private string YesNo(bool b) => b ? "yes" : "no";
}
