using Sholto.App.Decks.Loops;
using Sholto.Data.Loops;

namespace Sholto.App.Tests.Decks.Loops;

/// <summary>An <see cref="IManualLoopControl"/> scripted to be adjusting (or not), recording the jog ticks it is
/// offered.</summary>
internal sealed class AdjustingLoopControl(bool adjusting) : IManualLoopControl
{
    private readonly bool _adjusting = adjusting;

    public List<int> Ticks { get; } = [];

    public void PressIn(int deck) { }
    public void PressOut(int deck) { }
    public void Reloop(int deck) { }
    public void ReloopOrExit(int deck) { }
    public void ToggleAdjust(int deck, LoopEdge edge) { }
    public void MoveEdge(int deck, LoopEdge edge, double sec) { }

    public bool TryAdjust(int deck, int jogDelta)
    {
        Ticks.Add(jogDelta);
        return _adjusting;
    }

    public bool IsAdjusting(int deck) => _adjusting;
}
