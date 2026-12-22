using Sholto.App.Analysis.Music;

namespace Sholto.App.Tests.Music;

/// <summary>Pins every <see cref="MusicStyleOptions"/> default, so a change to the dance tags is a deliberate edit here too.</summary>
public sealed class MusicStyleOptionsDefaultsTests
{
    [Fact]
    public void Defaults_ArePinned()
    {
        var o = new MusicStyleOptions();
        Assert.Equal(new[]
        {
            "drum", "dnb", "jungle", "neurofunk", "liquid", "house", "techno", "trance", "dubstep", "garage",
            "breakbeat", "breaks", "bassline", "hardstyle", "hardcore", "edm", "dance", "electro",
        }, o.DanceGenres);
    }
}
