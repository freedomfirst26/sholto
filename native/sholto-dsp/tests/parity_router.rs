//! `Output/CueOutputRouter{,BufferLayout}Tests.cs` and `Headphones/HeadphoneMixTests.cs`, over the bus gains and the deck
//! mix: the sums the C# router makes per buffer. Turning the knob on a running engine is an engine-level test.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod parity_support;

use parity_support::DotNetRandom;
use sholto_dsp::bus::mix::{BusGains, HeadphoneMix, bus_gains, mix_deck_into};

fn mix(buf: &mut [f32], stereo: &[f32], frames: usize, channels: usize, master: f32, cue: f32) {
    mix_deck_into(buf, stereo, frames, channels, BusGains { master, cue });
}

#[test]
fn four_channels_carry_the_master_on_1_2_and_the_cue_on_3_4() {
    let mut buf = [0.0; 4];
    mix(&mut buf, &[1.0, 2.0], 1, 4, 0.5, 1.0);
    assert_eq!(buf, [0.5, 1.0, 1.0, 2.0]);
}

#[test]
fn the_cue_is_before_the_fader() {
    let mut buf = [0.0; 4];
    mix(&mut buf, &[1.0, 1.0], 1, 4, 0.0, 1.0);
    assert_eq!(buf, [0.0, 0.0, 1.0, 1.0]);
}

#[test]
fn two_channels_take_the_master_only() {
    let mut buf = [0.0; 2];
    mix(&mut buf, &[1.0, 1.0], 1, 2, 1.0, 1.0);
    assert_eq!(buf, [1.0, 1.0]);
}

#[test]
fn two_decks_sum() {
    let mut buf = [0.0; 4];
    mix(&mut buf, &[1.0, 1.0], 1, 4, 1.0, 0.0);
    mix(&mut buf, &[2.0, 2.0], 1, 4, 1.0, 1.0);
    assert_eq!(buf, [3.0, 3.0, 2.0, 2.0]);
}

#[test]
fn known_levels_land_master_in_0_1_and_cue_in_2_3() {
    let mut buf = [0.0; 4];
    mix(&mut buf, &[0.1, 0.2], 1, 4, 1.0, 0.0);
    mix(&mut buf, &[0.4, 0.8], 1, 4, 0.0, 1.0);
    assert_eq!(buf, [0.1, 0.2, 0.4, 0.8]);
}

#[test]
fn a_cued_deck_with_the_fader_down_adds_nothing_to_the_master() {
    let mut buf = [0.0_f32; 4 * 8];
    let stereo: [f32; 16] = std::array::from_fn(|i| 0.5 + i as f32 * 0.01);
    mix(&mut buf, &stereo, 8, 4, 0.0, 1.0);
    for frame in buf.chunks_exact(4) {
        assert_eq!(frame[..2], [0.0, 0.0]);
        assert!(frame[2] != 0.0 && frame[3] != 0.0);
    }
}

/// Values over several orders of magnitude, so that the rounding of each add is exercised.
fn value(rng: &mut DotNetRandom) -> f32 {
    let x = rng.next_double() * 2.0 - 1.0;
    let exponent = (rng.next_double() * 6.0) as i32 - 4;
    (x * 10_f64.powi(exponent)) as f32
}

#[test]
fn the_deck_mix_matches_the_scalar_loop_bit_for_bit() {
    #[allow(clippy::approx_constant)] // The C# test's own gain, not 1/sqrt 2.
    const MASTER: f32 = 0.7071;
    const CUE: f32 = 1.3;
    for (channels, frames) in [
        (2, 1),
        (2, 7),
        (2, 513),
        (4, 1),
        (4, 7),
        (4, 513),
        (3, 7),
        (6, 513),
    ] {
        let mut rng = DotNetRandom::new((145 + channels * 1000 + frames) as i32);
        let stereo: Vec<f32> = (0..frames * 2).map(|_| value(&mut rng)).collect();
        let mut actual: Vec<f32> = (0..frames * channels).map(|_| value(&mut rng)).collect();
        let mut expected = actual.clone();
        mix(&mut actual, &stereo, frames, channels, MASTER, CUE);
        for f in 0..frames {
            let (l, r) = (stereo[f * 2], stereo[f * 2 + 1]);
            let o = f * channels;
            expected[o] += l * MASTER;
            expected[o + 1] += r * MASTER;
            if channels >= 4 {
                expected[o + 2] += l * CUE;
                expected[o + 3] += r * CUE;
            }
        }
        for (i, (e, a)) in expected.iter().zip(&actual).enumerate() {
            assert_eq!(
                e.to_bits(),
                a.to_bits(),
                "{channels} ch {frames}: sample {i}"
            );
        }
    }
}

#[test]
fn the_deck_mix_allocates_nothing() {
    for channels in [2, 4] {
        let stereo = vec![0.0; 513 * 2];
        let mut buf = vec![0.0; 513 * channels];
        no_alloc::run(|| mix(&mut buf, &stereo, 513, channels, 0.5, 1.0));
    }
}

const FRAMES: usize = 4800;
const MASTER_TONE: f64 = 440.0;
const CUE_TONE: f64 = 1000.0;
/// dBFS below which a side counts as silent.
const SILENT: f64 = -90.0;

/// The knob as the FLX4 sends it, on the crossfader's equal-power curve with exact ends.
fn knob(midi: u32) -> HeadphoneMix {
    let position = f64::from(midi) / 127.0;
    if midi == 0 {
        HeadphoneMix::new(1.0, 0.0)
    } else if midi >= 127 {
        HeadphoneMix::new(0.0, 1.0)
    } else {
        let angle = position * (std::f64::consts::PI / 2.0);
        HeadphoneMix::new(angle.cos() as f32, angle.sin() as f32)
    }
}

/// One steady sine on both channels with a fixed master gain and cue flag.
#[derive(Clone, Copy)]
struct Source {
    hz: f64,
    master: f32,
    cue: bool,
}

impl Source {
    fn samples(self) -> Vec<f32> {
        let step = std::f64::consts::TAU * self.hz / 48_000.0;
        (0..FRAMES)
            .flat_map(|n| [(f64::from(0.5_f32) * (step * n as f64).sin()) as f32; 2])
            .collect()
    }
}

/// The 440 Hz deck plays on the master only, the 1 kHz deck on the cue only.
const ON_MASTER: Source = Source {
    hz: MASTER_TONE,
    master: 1.0,
    cue: false,
};
const ON_CUE: Source = Source {
    hz: CUE_TONE,
    master: 0.0,
    cue: true,
};

fn render(decks: &[Source], master_cue: bool, mix: Option<HeadphoneMix>) -> Vec<f32> {
    let mut buf = vec![0.0; FRAMES * 4];
    for deck in decks {
        let gains = bus_gains(deck.cue, deck.master, master_cue, mix);
        mix_deck_into(&mut buf, &deck.samples(), FRAMES, 4, gains);
    }
    buf
}

/// Peak amplitude of one tone in one channel: a single DFT bin.
fn amplitude(buf: &[f32], channel: usize, hz: f64) -> f64 {
    let w = std::f64::consts::TAU * hz / 48_000.0;
    let (mut re, mut im) = (0.0, 0.0);
    for (f, frame) in buf.chunks_exact(4).enumerate() {
        let x = f64::from(frame[channel]);
        re += x * (w * f as f64).cos();
        im -= x * (w * f as f64).sin();
    }
    2.0 * (re * re + im * im).sqrt() / (buf.len() / 4) as f64
}

fn dbfs(buf: &[f32], channel: usize, hz: f64) -> f64 {
    let a = amplitude(buf, channel, hz);
    if a <= 0.0 {
        f64::NEG_INFINITY
    } else {
        20.0 * a.log10()
    }
}

fn assert_full_level(db: f64) {
    assert!((-6.1..=-5.9).contains(&db), "{db} dBFS");
}

#[test]
fn fully_cue_carries_only_the_cued_deck() {
    let buf = render(&[ON_MASTER, ON_CUE], false, Some(knob(0)));
    for channel in [2, 3] {
        assert_full_level(dbfs(&buf, channel, CUE_TONE));
        assert!(
            dbfs(&buf, channel, MASTER_TONE) < SILENT,
            "master bleeds into CUE"
        );
    }
}

#[test]
fn fully_master_carries_only_the_master_mix() {
    let buf = render(&[ON_MASTER, ON_CUE], false, Some(knob(127)));
    for channel in [2, 3] {
        assert_full_level(dbfs(&buf, channel, MASTER_TONE));
        assert!(
            dbfs(&buf, channel, CUE_TONE) < SILENT,
            "cue bleeds into MASTER"
        );
    }
}

#[test]
fn the_ends_are_exact_zero_on_the_other_side() {
    let cue_end = render(&[ON_MASTER], false, Some(knob(0)));
    let master_end = render(&[ON_CUE], false, Some(knob(127)));
    for buf in [cue_end, master_end] {
        assert!(buf.chunks_exact(4).all(|f| f[2] == 0.0 && f[3] == 0.0));
    }
}

#[test]
fn the_middle_blends_both_at_equal_power() {
    let buf = render(&[ON_MASTER, ON_CUE], false, Some(knob(64)));
    let cue = amplitude(&buf, 2, CUE_TONE) / 0.5;
    let master = amplitude(&buf, 2, MASTER_TONE) / 0.5;
    for side in [cue, master] {
        let db = 20.0 * side.log10();
        assert!((-3.5..=-2.5).contains(&db), "{db} dB");
    }
    let power = cue * cue + master * master;
    assert!((0.999..=1.001).contains(&power), "{power}");
}

#[test]
fn turning_from_cue_to_master_moves_the_balance_monotonically() {
    let (mut last_cue, mut last_master) = (f64::MAX, f64::MIN);
    for midi in (0..=127).step_by(9) {
        let buf = render(&[ON_MASTER, ON_CUE], false, Some(knob(midi)));
        let cue = amplitude(&buf, 2, CUE_TONE);
        let master = amplitude(&buf, 2, MASTER_TONE);
        assert!(cue < last_cue, "cue did not fall at {midi}");
        assert!(master > last_master, "master did not rise at {midi}");
        (last_cue, last_master) = (cue, master);
    }
}

#[test]
fn the_master_output_ignores_the_knob() {
    for midi in [0, 64, 127] {
        let buf = render(&[ON_MASTER, ON_CUE], false, Some(knob(midi)));
        assert_full_level(dbfs(&buf, 0, MASTER_TONE));
        assert!(
            dbfs(&buf, 0, CUE_TONE) < SILENT,
            "a cued deck leaked onto the master at {midi}"
        );
    }
}

#[test]
fn without_a_knob_position_the_phones_carry_the_cue_side() {
    let buf = render(&[ON_MASTER, ON_CUE], false, None);
    assert_full_level(dbfs(&buf, 2, CUE_TONE));
    assert!(dbfs(&buf, 2, MASTER_TONE) < SILENT);
}

#[test]
fn the_phones_and_the_speakers_carry_exactly_the_expected_mix() {
    const MASTER1: f32 = 0.8;
    const MASTER2: f32 = 0.3;
    for (cue1, cue2) in [(false, false), (true, false), (false, true), (true, true)] {
        for turned in [None, Some(0), Some(64), Some(127)] {
            for master_cue in [false, true] {
                let decks = [
                    Source {
                        hz: MASTER_TONE,
                        master: MASTER1,
                        cue: cue1,
                    },
                    Source {
                        hz: CUE_TONE,
                        master: MASTER2,
                        cue: cue2,
                    },
                ];
                let position = turned.map(knob);
                let actual = render(&decks, master_cue, position);
                let cue_gain = position.map_or(1.0, |m| m.cue);
                let master_gain = position.map_or(if master_cue { 1.0 } else { 0.0 }, |m| m.master);
                let on = |cue: bool| if cue { 1.0_f32 } else { 0.0 };
                let phones1 = on(cue1) * cue_gain + MASTER1 * master_gain;
                let phones2 = on(cue2) * cue_gain + MASTER2 * master_gain;
                let (tone1, tone2) = (decks[0].samples(), decks[1].samples());
                for (f, frame) in actual.chunks_exact(4).enumerate() {
                    let speakers = tone1[f * 2] * MASTER1 + tone2[f * 2] * MASTER2;
                    let phones = tone1[f * 2] * phones1 + tone2[f * 2] * phones2;
                    assert!(
                        frame == [speakers, speakers, phones, phones],
                        "frame {f}: knob {turned:?}, MASTER CUE {master_cue}, CUE {cue1}/{cue2}"
                    );
                }
            }
        }
    }
}
