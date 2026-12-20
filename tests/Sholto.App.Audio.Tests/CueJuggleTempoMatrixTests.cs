using Xunit;

namespace Sholto.App.Audio.Tests;

/// <summary>Bug 2026-12-20 ~04:35Z (desk, DDJ-FLX4): deck 1 playing at 174 BPM, deck 2 loaded at 172 BPM and paused.
/// the maintainer tapped CUE on deck 2 in time with deck 1 (cue-play to line it up) and deck 1, the playing deck, dropped
/// to 172: it took the cued deck's tempo. Replayed on two real decks (<see cref="CueJuggleRig"/>): deck 1 plays,
/// deck 2 gets repeated CUE press / hold / release on deck 1's downbeats, a SHIFT + CUE (back to the start) and a
/// CUE + PLAY latch, with Magnalock on and off, BEAT SYNC on deck 2 or not, deck 2's tempo fader moved or not, and
/// deck 1's jog touched earlier, deck 2's touched during the holds, or neither. Deck 1's tempo must stay exactly
/// 174 on every frame: only the DJ syncing a deck makes it follow, never the other deck being cued.</summary>
public sealed class CueJuggleTempoMatrixTests
{
    private static readonly double[] Holds = [0.3, 1.0, 2.5, 0.6, 1.5, 3.0, 0.4, 2.0];

    public static TheoryData<bool, bool, bool, string> Matrix()
    {
        var data = new TheoryData<bool, bool, bool, string>();
        foreach (bool magnet in new[] { true, false })
        foreach (bool sync in new[] { true, false })
        foreach (bool faderMoved in new[] { true, false })
        foreach (string jog in new[] { "none", "deck1-earlier", "deck2-during" })
            data.Add(magnet, sync, faderMoved, jog);
        return data;
    }

    [Theory]
    [MemberData(nameof(Matrix))]
    public void Cueing_the_idle_deck_never_changes_the_playing_decks_tempo(bool magnet, bool sync, bool faderMoved, string jog)
    {
        using var rig = new CueJuggleRig(magnet);
        rig.StartDeck1(10.0);
        rig.Render(2.0);
        Assert.Equal(CueJuggleRig.Bpm1, rig.Session1.EffectiveBpm);
        Assert.False(rig.Session2.IsPlaying);

        if (jog == "deck1-earlier")
        {
            // A nudge on the playing deck's side ring, long before the cueing starts.
            rig.SideRing(0, 8);
            rig.Render(3.0);
        }
        if (faderMoved) rig.Session2.SetTempoPosition(0.54);
        if (sync) rig.Magnet.SyncTo(1);
        rig.Render(0.5);

        for (int i = 0; i < Holds.Length; i++)
        {
            rig.RenderToDeck1Downbeat();
            rig.Core.CuePoint.Press(1, true);
            if (jog == "deck2-during" && i % 2 == 0) rig.TouchTurnLift(1, 2);
            rig.Render(Holds[i]);
            rig.Core.CuePoint.Press(1, false);
            rig.Render(0.5);
        }

        // SHIFT + CUE: back to the start, then one more cue-play in time.
        rig.Session2.Transport.SeekToFraction(0);
        rig.Render(0.3);
        rig.RenderToDeck1Downbeat();
        rig.Core.CuePoint.Press(1, true);
        rig.Render(2.0);
        rig.Core.CuePoint.Press(1, false);
        rig.Render(0.5);

        // CUE + PLAY: the preview latches and deck 2 plays on beside deck 1.
        rig.RenderToDeck1Downbeat();
        rig.Core.CuePoint.Press(1, true);
        rig.Render(0.2);
        rig.Core.Playback.OnPlayPressed(1);
        rig.Core.CuePoint.Press(1, false);
        rig.Render(6.0);
        Assert.True(rig.Session2.IsPlaying);

        Assert.True(rig.WorstDeck1Bpm == CueJuggleRig.Bpm1,
            $"magnet={magnet} sync={sync} faderMoved={faderMoved} jog={jog}: deck 1 went to {rig.WorstDeck1Bpm:F3} BPM " +
            $"(first at {rig.FirstDeck1Change:F2} s), now {rig.Session1.EffectiveBpm:F3}");
        Assert.Equal(CueJuggleRig.Bpm1, rig.Session1.EffectiveBpm);
        // Magnalock still works, the right way round: the deck that came in follows the one that was playing.
        if (magnet) Assert.Equal(CueJuggleRig.Bpm1, rig.Session2.EffectiveBpm, CueJuggleRig.Bpm1 * 0.01);
    }
}
