using Sholto.App.Audio.Effects;
using Sholto.Data.Effects;

namespace Sholto.App.Audio.BeatFx;

/// <summary>The fixed Beat FX catalogue: Echo → Reverb → Flanger → Filter (FX SELECT wraps after Filter). Echo's beat range
/// matches <see cref="EchoEffect"/>'s Beats parameter.</summary>
public sealed class BeatFxCatalog : IBeatFxCatalog
{
    public BeatFxCatalog()
    {
        Entries =
        [
            new BeatFxEntry(DeckEffectIds.Echo, "Echo", 0.125, 4, 0.5),
            new BeatFxEntry(DeckEffectIds.Reverb, "Reverb", 1, 16, 4),
            new BeatFxEntry(DeckEffectIds.Flanger, "Flanger", 1, 32, 16),
            new BeatFxEntry(DeckEffectIds.BeatFxFilter, "Filter", 1, 32, 8),
        ];
    }

    /// <inheritdoc/>
    public IReadOnlyList<BeatFxEntry> Entries { get; }
}
