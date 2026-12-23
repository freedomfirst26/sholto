using Sholto.Data.Cues;
using Sholto.App.Decks;
using Sholto.App.Library.Markers;

namespace Sholto.App.Tests.Library;

/// <summary>Hot cues that do nothing, for tests of something else.</summary>
internal sealed class NullDeckHotCues : IDeckHotCues
{
    public void Attach(IHotCueStore store) { }
    public void Press(int deck, int pad, bool pressed) { }
    public bool LatchPreview(int deck) => false;
    public void Delete(int deck, int pad) { }
    public void SetMode(int deck, int pad, HotCueTriggerMode mode) { }
    public void SetAtPlayhead(int deck, int pad) { }
    public void Update(int deck, int pad, Sholto.Data.Mixer.CueColour colour, string? name) { }
    public Task ReloadAsync(int deck) => Task.CompletedTask;
}
