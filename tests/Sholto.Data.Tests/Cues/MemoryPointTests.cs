using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Mixer;

namespace Sholto.Data.Tests.Cues;

public class MemoryPointTests
{
    [Fact]
    public void IsLoopIsTrueOnlyWithAnEnd()
    {
        Assert.False(new MemoryPoint(1, 2.0, null, CueColour.Red, null, false).IsLoop);
        Assert.True(new MemoryPoint(1, 2.0, 4.0, CueColour.Red, null, false).IsLoop);
    }

    [Fact]
    public void DeckMemoryChangedAndDeckLoopEditChangedTakeTheDeckSlot()
    {
        Assert.Equal(1, new DeckMemoryChanged(1, []).Slot);
        Assert.Equal(1, new DeckLoopEditChanged(1, 10.0, LoopEdge.None).Slot);
    }

    [Fact]
    public void MarkerAddedIsAMemoryCueByDefault()
    {
        Assert.False(new MarkerAdded(0, 5.0).IsLoop);
        Assert.True(new MarkerAdded(0, 5.0, IsLoop: true).IsLoop);
    }
}
