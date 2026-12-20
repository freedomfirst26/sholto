namespace Sholto.App.Audio.BeatFx;

/// <summary>The effects the Beat FX unit offers, in FX SELECT order.</summary>
public interface IBeatFxCatalog
{
    /// <summary>The effects in FX SELECT order; the index of an entry is its slot in the <c>beatfx</c> rack.</summary>
    IReadOnlyList<BeatFxEntry> Entries { get; }
}
