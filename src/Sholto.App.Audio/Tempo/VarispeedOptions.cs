using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Tempo;

/// <summary>How the in-memory playback providers (<see cref="ScratchDataProvider"/>,
/// <see cref="StemMixDataProvider"/>) read the track at a signed vinyl-style speed,
/// supplied via the standard <c>IOptions&lt;VarispeedOptions&gt;</c> pipeline and read once
/// in each provider's constructor (and once in <see cref="Resampling.SincKernel"/>'s).</summary>
public sealed class VarispeedOptions
{
    /// <summary>The fastest the reader moves through the track, in either direction, as a
    /// multiple of normal speed. A requested speed beyond it (a very fast platter spin) is read at this speed
    /// instead. Default 8: past that a backspin is pure whoosh and the anti-alias filter would
    /// read ever more source frames per output frame for no audible gain.</summary>
    public double MaxSpeed { get; set; } = 8;

    /// <summary>Source frames the windowed-sinc reader weighs per output frame at up to 1x (beyond 1x the
    /// window widens by the speed). Rounded up to a multiple of 8 (one Vector256). Default 32: 10-15 kHz within
    /// 0.01 dB and images below -90 dB, at well under 1 % of the audio callback.</summary>
    public int SincTaps { get; set; } = 32;

    /// <summary>Fractional positions the sinc kernel is tabulated at per source frame; the reader blends the two
    /// nearest. Default 256.</summary>
    public int SincPhases { get; set; } = 256;

    /// <summary>Low-pass cutoff of the sinc kernel as a fraction of the source Nyquist (24 kHz at 48 kHz),
    /// divided by the speed above 1x so a fast read cannot fold content above the output Nyquist back down.
    /// Default 0.9 (21.6 kHz at up to 1x).</summary>
    public double SincCutoff { get; set; } = 0.9;

    /// <summary>Kaiser window shape of the sinc kernel: higher buries the images deeper but widens the
    /// transition band. Default 9 (about 90 dB).</summary>
    public double SincKaiserBeta { get; set; } = 9;
}
