using Sholto.App.Analysis.Analyzers;
using Sholto.Data.Appearance;
using Sholto.App.Decks;
using Xunit;

namespace Sholto.App.Tests.Decks;

/// <summary>One deck's tempo control on its own: the BPM multiplier and what it asks the owner to persist,
/// the magnet flag, and the range stops.</summary>
public class DeckTempoControlTests
{
    private static BasicAnalysis MakeBasic(double bpm) => new(
        new WaveformPeaks(Min: [-0.5f], Max: [0.5f], Low: [0.1f], Mid: [0.2f], High: [0.3f], SamplesPerPeak: 1024, SampleRate: 48000),
        Bpm: bpm,
        BeatTimes: [],
        DownbeatTimes: []);

    private static (DeckTempoControl Control, ScriptedPorts Ports, List<double> Chosen, List<DeckChange> Changes) Build(double? bpm)
    {
        var ports = new ScriptedPorts(new TestDeckFactory().Create());
        if (bpm is { } b) ports.Loading.Analysis.Set(MakeBasic(b));
        var control = new DeckTempoControl(ports.Loading, ports.Tempo, new RecordingLogFactory().Create("Deck"));
        var chosen = new List<double>();
        var changes = new List<DeckChange>();
        control.BpmMultiplierChosen += chosen.Add;
        control.Changed += changes.Add;
        return (control, ports, chosen, changes);
    }

    [Fact]
    public void Toggling_at_120_halves_it_and_toggling_again_returns_to_unity_each_asking_to_persist()
    {
        var (control, ports, chosen, _) = Build(120);

        control.ToggleBpmOverride();
        Assert.Equal(0.5, control.BpmMultiplier);
        Assert.Equal(1.0f, ports.Tempo.PlaybackSpeed);

        control.ToggleBpmOverride();
        Assert.Equal(1.0, control.BpmMultiplier);
        Assert.Equal([0.5, 1.0], chosen);
    }

    [Fact]
    public void Toggling_below_120_doubles_it()
    {
        var (control, _, chosen, _) = Build(100);

        control.ToggleBpmOverride();

        Assert.Equal(2.0, control.BpmMultiplier);
        Assert.Equal([2.0], chosen);
    }

    [Fact]
    public void Halving_doubling_and_resetting_each_raise_BpmMultiplierChosen()
    {
        var (control, _, chosen, _) = Build(120);

        control.HalveBpm();
        control.DoubleBpm();
        control.ResetBpmMultiplier();

        Assert.Equal([0.5, 1.0, 1.0], chosen);
    }

    [Fact]
    public void Resetting_an_unchanged_multiplier_asks_to_persist_but_raises_no_change()
    {
        var (control, _, chosen, changes) = Build(120);

        control.ResetBpmMultiplier();

        Assert.Equal([1.0], chosen);
        Assert.DoesNotContain(DeckChange.BpmMultiplier, changes);
    }

    [Fact]
    public void Restoring_a_multiplier_raises_the_change_but_leaves_the_audio_speed_and_does_not_ask_to_persist()
    {
        var (control, ports, chosen, changes) = Build(120);

        control.RestoreMultiplier(2.0);

        Assert.Equal(2.0, control.BpmMultiplier);
        Assert.Equal(1.0f, ports.Tempo.PlaybackSpeed);
        Assert.Equal([DeckChange.BpmMultiplier], changes);
        Assert.Empty(chosen);
    }

    [Theory]
    [InlineData(0.5, 64.0)]
    [InlineData(2.0, 256.0)]
    public void A_half_or_double_correction_changes_the_bpm_once_and_the_audio_not_at_all(double multiplier, double shown)
    {
        var (control, ports, _, _) = Build(128);

        if (multiplier < 1) control.HalveBpm(); else control.DoubleBpm();

        Assert.Equal(shown, control.EffectiveBpm, 6);
        Assert.Equal(1.0f, ports.Tempo.PlaybackSpeed);
        Assert.False(control.IsTempoShifted);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(1.0)]
    [InlineData(2.0)]
    public void The_fader_moves_the_corrected_bpm_and_the_audio_by_the_same_share(double multiplier)
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.16);
        control.RestoreMultiplier(multiplier);

        control.SetTempoPosition(0.75);   // half way up a 16 % range

        Assert.Equal(1.08, ports.Tempo.PlaybackSpeed, 5);
        Assert.Equal(128 * multiplier * 1.08, control.EffectiveBpm, 3);
        Assert.True(control.IsTempoShifted);
    }

    [Fact]
    public void A_magnet_match_sets_the_flag_and_clearing_it_raises_once()
    {
        var (control, ports, _, changes) = Build(128);
        control.SetTempoRange(0.16);

        Assert.True(control.MatchEffectiveBpm(130.0));
        Assert.True(control.WasMagnetAdjusted);
        Assert.Equal(130.0, control.EffectiveBpm, 2);

        changes.Clear();
        control.ClearMagnet();
        control.ClearMagnet();

        Assert.False(control.WasMagnetAdjusted);
        Assert.Equal([DeckChange.MagnetAdjusted], changes);
    }

    [Fact]
    public void Moving_the_fader_clears_the_magnet_flag()
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.16);
        control.MatchEffectiveBpm(130.0);

        control.SetTempoPosition(ports.Tempo.TempoPosition);

        Assert.False(control.WasMagnetAdjusted);
    }

    [Fact]
    public void After_a_magnet_match_a_fader_move_that_has_not_reached_the_matched_position_changes_nothing()
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.16);
        control.MatchEffectiveBpm(130.0);
        double matchedPosition = ports.Tempo.TempoPosition;
        double matchedBpm = control.EffectiveBpm;

        control.SetTempoPosition(0.5);
        control.SetTempoPosition(0.5 - 1.0 / 127);

        Assert.Equal(matchedPosition, ports.Tempo.TempoPosition);
        Assert.Equal(matchedBpm, control.EffectiveBpm);
        Assert.True(control.WasMagnetAdjusted);
    }

    [Fact]
    public void The_fader_takes_over_again_once_it_crosses_the_matched_position()
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.16);
        control.MatchEffectiveBpm(130.0);
        double matchedPosition = ports.Tempo.TempoPosition;

        control.SetTempoPosition(matchedPosition - 0.2);
        Assert.Equal(matchedPosition, ports.Tempo.TempoPosition);

        control.SetTempoPosition(matchedPosition + 0.2);

        Assert.Equal(matchedPosition + 0.2, ports.Tempo.TempoPosition, 6);
        Assert.False(control.WasMagnetAdjusted);
    }

    [Fact]
    public void A_bpm_difference_of_five_thousandths_is_matched()
    {
        var (control, _, _, _) = Build(128);
        control.SetTempoRange(0.16);

        Assert.True(control.MatchEffectiveBpm(128.005));
        Assert.Equal(128.005, control.EffectiveBpm, 4);
    }

    [Fact]
    public void Cycling_the_range_leaves_the_tempo_unchanged()
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.06);
        control.SetTempoPosition(0.8);
        double bpm = control.EffectiveBpm;

        for (var i = 0; i < 4; i++)
        {
            control.CycleTempoRange();
            Assert.Equal(bpm, control.EffectiveBpm, 4);
        }
        Assert.Equal(0.06, ports.Tempo.TempoRange);
    }

    [Fact]
    public void A_pitch_outside_the_new_range_is_kept_not_clamped()
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(1.00);
        control.SetTempoPosition(0.6);
        double bpm = control.EffectiveBpm;

        control.SetTempoRange(0.06);

        Assert.Equal(bpm, control.EffectiveBpm, 4);
        Assert.True(ports.Tempo.TempoPosition > 1.0);
    }

    [Fact]
    public void After_a_range_change_a_small_fader_move_does_not_jump_the_tempo()
    {
        var (control, _, _, _) = Build(128);
        control.SetTempoRange(0.06);
        control.SetTempoPosition(0.8);
        control.CycleTempoRange();
        double bpm = control.EffectiveBpm;

        control.SetTempoPosition(0.81);
        control.SetTempoPosition(0.82);

        Assert.Equal(bpm, control.EffectiveBpm, 4);
    }

    [Fact]
    public void After_a_range_change_the_fader_takes_over_once_it_crosses_the_current_pitch()
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.06);
        control.SetTempoPosition(0.8);
        control.CycleTempoRange();
        double heldPosition = ports.Tempo.TempoPosition;
        Assert.True(heldPosition < 0.8);
        double bpm = control.EffectiveBpm;

        control.SetTempoPosition(0.7);
        Assert.Equal(bpm, control.EffectiveBpm, 4);
        control.SetTempoPosition(heldPosition - 0.1);

        Assert.Equal(heldPosition - 0.1, ports.Tempo.TempoPosition, 6);
        Assert.NotEqual(bpm, control.EffectiveBpm, 2);
    }

    [Fact]
    public void A_range_change_keeps_a_magnet_match_and_its_takeover()
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.16);
        control.MatchEffectiveBpm(130.0);

        control.CycleTempoRange();

        Assert.True(control.WasMagnetAdjusted);
        Assert.Equal(130.0, control.EffectiveBpm, 3);
        control.SetTempoPosition(0.3);
        Assert.Equal(130.0, control.EffectiveBpm, 3);
    }

    [Fact]
    public void The_range_cycles_6_10_16_wide_and_back()
    {
        var (control, ports, _, _) = Build(null);
        control.SetTempoRange(0.06);

        var seen = new List<double>();
        for (var i = 0; i < 4; i++)
        {
            control.CycleTempoRange();
            seen.Add(ports.Tempo.TempoRange);
        }

        Assert.Equal([0.10, 0.16, 1.00, 0.06], seen);
    }

    // ---- A BPM chosen on purpose -----------------------------------------------------------------------

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_chosen_bpm_is_played_and_holds_until_the_fader_crosses_it(bool matchedFirst)
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.16);
        if (matchedFirst) control.MatchEffectiveBpm(130.0);

        Assert.True(control.SetEffectiveBpm(126.0));

        Assert.Equal(126.0, control.EffectiveBpm, 3);
        Assert.False(control.WasMagnetAdjusted);
        double chosen = ports.Tempo.TempoPosition;
        control.SetTempoPosition(chosen + 0.3);
        control.SetTempoPosition(chosen + 0.1);
        Assert.Equal(chosen, ports.Tempo.TempoPosition);

        control.SetTempoPosition(chosen - 0.1);

        Assert.Equal(chosen - 0.1, ports.Tempo.TempoPosition, 6);
    }

    [Fact]
    public void A_chosen_bpm_is_not_a_fader_reading()
    {
        var (control, _, _, _) = Build(128);
        control.SetTempoRange(0.16);

        Assert.True(control.SetEffectiveBpm(126.0));
        Assert.True(double.IsNaN(control.PhysicalTempoPosition));

        control.SetTempoPosition(0.9);
        Assert.True(control.SetEffectiveBpm(127.0));
        Assert.Equal(0.9, control.PhysicalTempoPosition);
    }

    [Theory]
    [InlineData(0.5, 65.0)]
    [InlineData(2.0, 260.0)]
    public void A_chosen_bpm_is_the_one_the_deck_shows_with_a_half_or_double_override(double multiplier, double bpm)
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.16);
        control.RestoreMultiplier(multiplier);

        Assert.True(control.SetEffectiveBpm(bpm));

        Assert.Equal(bpm, control.EffectiveBpm, 3);
        Assert.Equal(65.0 / 64.0, ports.Tempo.PlaybackSpeed, 5);
        Assert.Equal(multiplier, control.BpmMultiplier);
    }

    [Theory]
    [InlineData(200.0, 1.0)]
    [InlineData(60.0, 0.0)]
    public void A_chosen_bpm_out_of_reach_stops_at_the_end_of_the_range(double bpm, double position)
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.06);

        Assert.True(control.SetEffectiveBpm(bpm));

        Assert.Equal(position, ports.Tempo.TempoPosition);
    }

    [Theory]
    [InlineData(null, 126.0)]
    [InlineData(128.0, 0.0)]
    public void A_chosen_bpm_needs_an_analysed_tempo_and_a_real_bpm(double? analysed, double bpm)
    {
        var (control, ports, _, changes) = Build(analysed);
        double before = ports.Tempo.TempoPosition;
        changes.Clear();

        Assert.False(control.SetEffectiveBpm(bpm));

        Assert.Equal(before, ports.Tempo.TempoPosition);
        Assert.Empty(changes);
    }

    [Fact]
    public void Choosing_the_bpm_the_deck_already_has_succeeds_and_leaves_the_fader_in_charge()
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.16);
        control.SetTempoPosition(0.6);

        Assert.True(control.SetEffectiveBpm(control.EffectiveBpm));

        control.SetTempoPosition(0.8);
        Assert.Equal(0.8, ports.Tempo.TempoPosition);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_chosen_bpm_leaves_key_lock_and_the_range_alone(bool keyLock)
    {
        var (control, ports, _, _) = Build(128);
        control.SetTempoRange(0.16);
        control.SetKeyLock(keyLock);

        Assert.True(control.SetEffectiveBpm(126.0));

        Assert.Equal(keyLock, control.KeyLock);
        Assert.Equal(0.16, ports.Tempo.TempoRange);
    }
}
