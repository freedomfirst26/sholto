using Sholto.App.BeatFx;
using Sholto.Data.BeatFx;

namespace Sholto.App.Tests.BeatFx;

/// <summary>The Beat FX unit's options keep their documented defaults (plan D9 and D16).</summary>
public class BeatFxOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var options = new BeatFxOptions();

        Assert.Equal("echo", options.DefaultEffectId);
        Assert.Equal(0.5, options.DefaultLevel);
        Assert.Equal(0.1, options.LevelStep);
        Assert.Equal(BeatFxChannel.Both, options.DefaultChannel);
    }
}
