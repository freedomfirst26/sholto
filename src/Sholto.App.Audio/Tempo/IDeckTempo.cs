using Sholto.App.Audio.TimeStretch;

namespace Sholto.App.Audio.Tempo;

/// <summary>
/// A deck's tempo-fader model: the ± range the fader spans, the fader's
/// own position, the half/double BPM-click multiplier, and the resulting live
/// playback-speed multiplier. See <see cref="DeckTempo"/> for the
/// implementation moved out of <c>Deck</c>.
///
/// Tempo and pitch are separate things. With <see cref="KeyLock"/> off the deck
/// plays like vinyl: changing <see cref="PlaybackSpeed"/> shifts the pitch with
/// it. With Key lock on, <see cref="PlaybackSpeed"/> still sets how fast the
/// track moves (position, sync and Magnalock are unchanged), but the track keeps
/// its key: the audio is time-stretched instead of resampled.
/// </summary>
public interface IDeckTempo
{
    /// <summary>The ± range the tempo fader spans (0.06 = ±6%).</summary>
    double TempoRange { get; set; }

    /// <summary>0..1, 0.5 = no shift. The same value the FLX-4 fader sends.</summary>
    double TempoPosition { get; set; }

    /// <summary>Change the range without changing the playback speed: re-derives the fader position for the new
    /// range and returns it. The position is NOT clamped, so a speed outside the new range is kept (the returned
    /// position is then below 0 or above 1).</summary>
    double RescaleRange(double range);

    /// <summary>Half / double / unity playback multiplier driven by the
    /// BPM-click override on the deck. Compounds with the live tempo fader.</summary>
    double BpmMultiplier { get; set; }

    /// <summary>Live playback-speed multiplier (1.0 = unity), already
    /// factoring in both the fader's ±range shift and the BPM-click
    /// override.</summary>
    float PlaybackSpeed { get; }

    /// <summary>Key lock: change the tempo without changing the key. A deck starts at
    /// <see cref="KeyLockOptions.OnByDefault"/>. Never changes <see cref="PlaybackSpeed"/>; it only decides whether that speed shifts the pitch.</summary>
    bool KeyLock { get; set; }
}
