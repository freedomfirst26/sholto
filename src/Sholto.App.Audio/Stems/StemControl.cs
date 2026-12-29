using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Playback;

namespace Sholto.App.Audio.Stems;

/// <summary>
/// The 3 UI stem groups (drums / vocals / instrumental), extracted out of
/// <see cref="Deck"/>. Per-group state for the multiplicative model: audio
/// gain is always <c>active ? curvedLevel × cap : 0</c> so the pad-mute and the
/// level knob act as independent attenuators — same as a Pioneer mixer's
/// channel-mute + channel-fader. Pad-unmute restores whatever level was last
/// set on the knob (no auto-restore-to-unity); if both are zero, audio stays
/// silent and the user has to turn the knob to hear anything (the knob is the
/// source of truth for "where this stem should live").
///
/// Every setting is stored first and applied second, so one made while the stems
/// are still being made is not lost: <see cref="ApplyTo"/> hands them all to the
/// provider before it plays.
///
/// The audio itself is behind <see cref="IDeckPlayback"/>: a gain sent while the deck has no stems is dropped there.
/// </summary>
internal sealed class StemControl(IDeckPlayback playback) : IStemControl
{
    // The stem slots, in the engine's order.
    private const int Drums = 0, Vocals = 1, Bass = 2, Other = 3;
    private readonly IDeckPlayback _playback = playback;

    private readonly bool[]  _groupActive = { true, true, true };
    private readonly float[] _groupLevel  = { 1f, 1f, 1f };
    private readonly float[] _groupCap    = { 1f, 1f, 1f };

    /// <inheritdoc/>
    public void SetStemGroup(int group, bool active)
    {
        if ((uint)group >= 3) return;
        _groupActive[group] = active;
        ApplyGroupGain(group);
    }

    /// <inheritdoc/>
    public void SetStemGroupLevel(int group, double level)
    {
        if ((uint)group >= 3) return;
        float curved;
        if (level <= 0.08)      curved = 0f;
        else if (level >= 1.0)  curved = 1f;
        else                    curved = (float)((level - 0.08) / (1.0 - 0.08));
        _groupLevel[group] = curved;
        ApplyGroupGain(group);
    }

    /// <inheritdoc/>
    public void SetStemGroupCap(int group, double cap)
    {
        if ((uint)group >= 3) return;
        _groupCap[group] = (float)Math.Clamp(cap, 0.0, 1.0);
        ApplyGroupGain(group);
    }

    /// <summary>Give freshly prepared stems every group's current gain before they play: the stems may arrive after the DJ
    /// muted or turned one down, or while a transition holds a cap. Not on <see cref="IStemControl"/>; only Deck calls this.</summary>
    internal void ApplyTo(IPreparedStems prepared)
    {
        for (int g = 0; g < 3; g++) SetGroupGain(prepared, g);
    }

    private void ApplyGroupGain(int group) => SetGroupGain(null, group);

    private void SetGroupGain(IPreparedStems? prepared, int group)
    {
        float gain = _groupActive[group] ? _groupLevel[group] * _groupCap[group] : 0f;
        switch (group)
        {
            case 0: SetStemGain(prepared, Drums, gain); break;
            case 1: SetStemGain(prepared, Vocals, gain); break;
            default:
                SetStemGain(prepared, Bass, gain);
                SetStemGain(prepared, Other, gain);
                break;
        }
    }

    // To the prepared stems when there are some, else to the deck.
    private void SetStemGain(IPreparedStems? prepared, int stem, float gain)
    {
        if (prepared is null) _playback.SetStemGain(stem, gain);
        else prepared.SetGain(stem, gain);
    }

    /// <summary>Reset all 3 groups to unmuted/unity (a transition's cap stays, for the transition to release), as part of
    /// <see cref="Deck.ResetControls"/>. Not on <see cref="IStemControl"/> —
    /// only Deck calls this.</summary>
    internal void Reset()
    {
        for (int g = 0; g < 3; g++)
        {
            _groupActive[g] = true;
            _groupLevel[g]  = 1f;
            ApplyGroupGain(g);
        }
    }
}
