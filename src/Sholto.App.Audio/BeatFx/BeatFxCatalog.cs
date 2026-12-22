using Sholto.App.Audio.Effects;

namespace Sholto.App.Audio.BeatFx;

/// <summary>The fixed Beat FX catalogue: Echo → Reverb → Flanger → Filter (FX SELECT wraps after Filter). Echo's beat range
/// matches <see cref="EchoEffect"/>'s Beats parameter.</summary>
public sealed class BeatFxCatalog : IBeatFxCatalog
{
    public BeatFxCatalog()
    {
        Entries =
        [
            new BeatFxEntry(BeatFxIds.Echo, "Echo", 0.125, 4, 0.5),
            new BeatFxEntry(BeatFxIds.Reverb, "Reverb", 1, 16, 4),
            new BeatFxEntry(BeatFxIds.Flanger, "Flanger", 1, 32, 16),
            new BeatFxEntry(BeatFxIds.Filter, "Filter", 1, 32, 8),
        ];
    }

    /// <inheritdoc/>
    public IReadOnlyList<BeatFxEntry> Entries { get; }
}
