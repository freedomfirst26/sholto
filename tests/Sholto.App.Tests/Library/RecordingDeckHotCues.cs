using Sholto.Data.Cues;
using Sholto.App.Decks;
using Sholto.App.Library.Markers;

namespace Sholto.App.Tests.Library;

/// <summary>Records the hot-cue calls it gets.</summary>
internal sealed class RecordingDeckHotCues : IDeckHotCues
{
    public List<string> Calls { get; } = [];

    public void Attach(IHotCueStore store) { }
    public void Press(int deck, int pad, bool pressed) => Calls.Add($"press {deck} {pad} {pressed}");
    public bool LatchPreview(int deck)
    {
        Calls.Add($"latch {deck}");
        return false;
    }

    public void Delete(int deck, int pad) => Calls.Add($"delete {deck} {pad}");
    public void SetMode(int deck, int pad, HotCueTriggerMode mode) => Calls.Add($"mode {deck} {pad} {mode}");
    public void SetAtPlayhead(int deck, int pad) { }
    public void Update(int deck, int pad, Sholto.Data.Mixer.CueColour colour, string? name) { }

    public Task ReloadAsync(int deck)
    {
        Calls.Add($"reload {deck}");
        return Task.CompletedTask;
    }
}
