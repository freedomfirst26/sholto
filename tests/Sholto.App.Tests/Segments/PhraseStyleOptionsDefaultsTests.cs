using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.App.Tests.Segments;

/// <summary>Pins every <see cref="PhraseStyleOptions"/> default, so a change to the dance tags is a deliberate edit here too.</summary>
public sealed class PhraseStyleOptionsDefaultsTests
{
    [Fact]
    public void Defaults_ArePinned()
    {
        var o = new PhraseStyleOptions();
        Assert.Equal(new[]
        {
            "drum", "dnb", "jungle", "neurofunk", "liquid", "house", "techno", "trance", "dubstep", "garage",
            "breakbeat", "breaks", "bassline", "hardstyle", "hardcore", "edm", "dance", "electro",
        }, o.DanceGenres);
    }
}
