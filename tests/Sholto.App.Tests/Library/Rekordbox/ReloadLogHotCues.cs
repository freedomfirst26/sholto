using Sholto.Data.Cues;
using Sholto.App.Decks;
using Sholto.App.Library.Markers;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>Deck hot cues that write each reload to a shared log and do nothing else.</summary>
internal sealed class ReloadLogHotCues(List<string> log) : IDeckHotCues
{
    private readonly List<string> _log = log;

    public void Attach(IHotCueStore store) { }
    public void Press(int deck, int pad, bool pressed) { }
    public bool LatchPreview(int deck) => false;
    public void Delete(int deck, int pad) { }
    public void SetMode(int deck, int pad, HotCueTriggerMode mode) { }
    public void SetAtPlayhead(int deck, int pad) { }
    public void Update(int deck, int pad, Sholto.Data.Mixer.CueColour colour, string? name) { }

    public Task ReloadAsync(int deck)
    {
        _log.Add($"hot cues {deck}");
        return Task.CompletedTask;
    }
}
