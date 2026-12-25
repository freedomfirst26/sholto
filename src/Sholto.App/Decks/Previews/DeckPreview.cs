namespace Sholto.App.Decks.Previews;

/// <summary>See <see cref="IDeckPreview"/>.</summary>
public sealed class DeckPreview : IDeckPreview
{
    // The owner: a hot-cue pad (0 and up), CUE or nobody.
    private const int Nobody = -1;
    private const int Cue = -2;

    private int _owner = Nobody;

    public bool IsOn => _owner != Nobody;

    public bool IsCue => _owner == Cue;

    public bool IsPad(int pad) => pad >= 0 && _owner == pad;

    public void TakeForCue() => _owner = Cue;

    public void TakeForPad(int pad) => _owner = pad;

    public void End() => _owner = Nobody;

    public bool Latch()
    {
        if (!IsOn) return false;
        End();
        return true;
    }
}
