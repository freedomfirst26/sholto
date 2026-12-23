namespace Sholto.App.Decks;

/// <summary>
/// Auto gain: each deck is levelled so its track plays at <see cref="TargetLufs"/>, under TRIM.
///
/// Why -10 LUFS: it sits in the middle of how dance music is mastered today (roughly -6 to -12 LUFS integrated), so a
/// typical club track moves only a few dB, about a TRIM nudge, and the decks stay about as loud as they were before auto
/// gain; quieter catalogue tracks (-14 to -16) come up 4 to 6 dB, well inside <see cref="MaxBoostDb"/>. A streaming
/// target such as -14 LUFS would turn nearly every club master down 5 to 8 dB and leave the DJ riding the master to get
/// it back; -23 (broadcast) far more. Boosting a quiet but full-peak track can push its peaks over full scale on the
/// deck; Sholto mixes in floating point, so nothing clips there, and the master stage (6 dB of headroom, then a limiter
/// at -1 dBFS, see <c>GainStagingOptions</c>) catches it.
/// </summary>
public sealed class AutoGainOptions
{
    /// <summary>Whether auto gain is on before the DJ has chosen (the setting, once chosen, wins).</summary>
    public bool OnByDefault { get; set; } = true;

    /// <summary>Whether the auto gain chip shows on the decks before the DJ has chosen (Settings ▸ Show auto gain on the decks).
    /// The gain is always on the deck's hover text.</summary>
    public bool ShowChipByDefault { get; set; }

    /// <summary>The integrated loudness every track is levelled to, in LUFS.</summary>
    public double TargetLufs { get; set; } = -10.0;

    /// <summary>The most a quiet track is turned up, in dB: a near-silent ambient piece is not dragged up to club level.</summary>
    public double MaxBoostDb { get; set; } = 9.0;

    /// <summary>The most a loud track is turned down, in dB.</summary>
    public double MaxCutDb { get; set; } = 12.0;

    /// <summary>How fast, in dB per second, a track already playing when its loudness becomes known is moved to its level:
    /// slow enough that the room does not hear a step (the full 9 dB of boost takes 4.5 s).</summary>
    public double RampDbPerSec { get; set; } = 2.0;
}
