namespace Sholto.App.Audio.TimeStretch;

/// <summary>Key lock (tempo without pitch) tunables, supplied via the standard
/// <c>IOptions&lt;KeyLockOptions&gt;</c> pipeline and read once in each constructor that takes them.</summary>
public sealed class KeyLockOptions
{
    /// <summary>Grain length in frames (1536 = 32 ms at 48 kHz). The hop between grains is half of it.
    /// Must be even. Longer grains are smoother on sustained chords and flam more on sharp transients.</summary>
    public int WindowFrames { get; set; } = 1536;

    /// <summary>How far, either way, each grain may move from the nominal playhead to line up with the one
    /// before it, in frames (256 = ±5.3 ms at 48 kHz). Also the most an audible beat sits off the playhead.</summary>
    public int SearchFrames { get; set; } = 256;

    /// <summary>Step of the coarse similarity search and the sample stride it compares with; the fine search
    /// around the coarse winner runs at full rate. Higher is cheaper and coarser.</summary>
    public int CorrelationDecimation { get; set; } = 4;

    /// <summary>Slowest speed Key lock stretches at; below it the deck plays as vinyl.</summary>
    public double MinSpeed { get; set; } = 0.5;

    /// <summary>Fastest speed Key lock stretches at; above it the deck plays as vinyl.</summary>
    public double MaxSpeed { get; set; } = 2.0;

    /// <summary>The most a deck's key can be shifted, up or down, in semitones. The further, the rougher it sounds.</summary>
    public int MaxKeyShiftSemitones { get; set; } = 6;

    /// <summary>Whether a deck starts with Key lock on before any remembered setting applies.</summary>
    public bool OnByDefault { get; set; } = true;
}
