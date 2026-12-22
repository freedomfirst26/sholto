using Sholto.App.Audio.Tempo;

namespace Sholto.App.Audio.Tests.Tempo;

public class VarispeedOptionsTests
{
    [Fact]
    public void Default_top_speed_is_8x()
    {
        var options = new VarispeedOptions();
        Assert.Equal(8.0, options.MaxSpeed);
    }

    [Fact]
    public void Default_sinc_kernel_is_32_taps_by_256_phases_cut_at_0_9_with_Kaiser_beta_9()
    {
        var options = new VarispeedOptions();
        Assert.Equal(32, options.SincTaps);
        Assert.Equal(256, options.SincPhases);
        Assert.Equal(0.9, options.SincCutoff);
        Assert.Equal(9.0, options.SincKaiserBeta);
    }
}
