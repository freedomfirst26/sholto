using Sholto.App.Decks;
using Sholto.App.Library.Markers;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>A deck cue point that writes each reload to a shared log and does nothing else.</summary>
internal sealed class ReloadLogCuePoint(List<string> log) : IDeckCuePoint
{
    private readonly List<string> _log = log;

    public void Attach(ICuePointStore store) { }
    public void Press(int deck, bool pressed) { }
    public bool LatchPreview(int deck) => false;

    public Task ReloadAsync(int deck)
    {
        _log.Add($"cue point {deck}");
        return Task.CompletedTask;
    }
}
