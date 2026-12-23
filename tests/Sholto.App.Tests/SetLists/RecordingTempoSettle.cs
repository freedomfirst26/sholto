using Sholto.App.SetLists;

namespace Sholto.App.Tests.SetLists;

internal sealed class RecordingTempoSettle : ITempoSettle
{
    public List<int> Begun { get; } = [];

    /// <summary>A deck is settling: begun and not cancelled since.</summary>
    public bool Active { get; private set; }

    public void Begin(int deck)
    {
        Begun.Add(deck);
        Active = true;
    }

    public void OnFrame() { }

    public void Cancel() => Active = false;
}
