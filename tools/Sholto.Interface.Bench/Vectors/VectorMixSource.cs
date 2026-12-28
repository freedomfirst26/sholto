using Sholto.App.Audio.Mixing;
using SoundFlow.Abstracts;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>A stand-in deck for the router. The one place the export meets <see cref="IMixSource"/>.</summary>
internal sealed class VectorMixSource(SoundComponent component) : IMixSource
{
    public SoundComponent Component { get; } = component;

    public bool CueActive { get; set; }

    public float MasterGain { get; set; }

    /// <summary>The peak the router reported in the last buffer; null when it reported none.</summary>
    public float? Peak { get; set; }

    public void ReportPostFaderPeak(float peak) => Peak = peak;
}
