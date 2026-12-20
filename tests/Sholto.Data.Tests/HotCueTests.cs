namespace Sholto.Data.Tests;

public class HotCueTests
{
    [Fact]
    public void Label_prefers_the_DJs_name()
    {
        var cue = new HotCue(0, 1, CueColour.Red, "Vocal in", "DROP 1");
        Assert.Equal("Vocal in", cue.Label);
    }

    [Fact]
    public void Label_falls_back_to_the_auto_name_then_null()
    {
        Assert.Equal("DROP 1", new HotCue(0, 1, CueColour.Red, null, "DROP 1").Label);
        Assert.Null(new HotCue(0, 1, CueColour.Red).Label);
    }
}
