//! Which path a buffer takes, and what crossing between them does (KeyLockProviderTests and the stretched cases of
//! HandoverFeedTests), over the track and over stems.

mod source_support;

use source_support::*;

const BUFFER: usize = 960;

/// A deck with `track` on it, read either as the whole track or as stems with the track in the drums.
struct Kind {
    rig: Rig,
    track: Vec<f32>,
    stems: Option<Stems>,
}

impl Kind {
    fn both(track: &[f32], key_lock: bool) -> [Self; 2] {
        [false, true].map(|on_stems| {
            let mut rig = Rig::new();
            rig.deck.load(track.len() as u64);
            rig.deck.set_key_lock(key_lock);
            Self {
                rig,
                track: track.to_vec(),
                stems: on_stems.then(|| Stems::of(track)),
            }
        })
    }

    fn read(&mut self) -> (usize, Vec<f32>) {
        match &self.stems {
            Some(stems) => self.rig.stems(stems, BUFFER),
            None => self.rig.track(&self.track, BUFFER),
        }
    }

    fn left(&mut self, buffers: usize) -> Vec<f32> {
        (0..buffers)
            .flat_map(|_| {
                let (written, out) = self.read();
                assert_eq!(written, BUFFER);
                left(&out)
            })
            .collect()
    }
}

fn hann(signal: &[f32]) -> Vec<f64> {
    let n = signal.len() as f64;
    signal
        .iter()
        .enumerate()
        .map(|(i, &v)| {
            f64::from(v) * (0.5 - 0.5 * (2.0 * std::f64::consts::PI * i as f64 / n).cos())
        })
        .collect()
}

/// Power at `hz` in a windowed signal (Goertzel).
fn power(windowed: &[f64], hz: f64) -> f64 {
    let coeff = 2.0 * (2.0 * std::f64::consts::PI * hz / RATE as f64).cos();
    let (mut one, mut two) = (0.0, 0.0);
    for &v in windowed {
        let next = v + coeff * one - two;
        two = one;
        one = next;
    }
    one * one + two * two - coeff * one * two
}

/// The loudest frequency between 800 and 1300 Hz, to half a hertz.
fn dominant_hz(signal: &[f32]) -> f64 {
    let windowed = hann(signal);
    (1_600..=2_600)
        .map(|half| f64::from(half) / 2.0)
        .max_by(|&a, &b| power(&windowed, a).total_cmp(&power(&windowed, b)))
        .unwrap()
}

#[test]
fn the_pitch_stays_put_with_key_lock_and_moves_without() {
    let track = sine(4 * RATE, 1_000.0);
    for speed in [1.08_f32, 0.92] {
        for key_lock in [true, false] {
            for mut kind in Kind::both(&track, key_lock) {
                kind.rig.deck.set_speed(speed);
                let signal = kind.left(2 * RATE / BUFFER);
                let expected = if key_lock {
                    1_000.0
                } else {
                    1_000.0 * f64::from(speed)
                };
                let hz = dominant_hz(&signal[RATE / 2..]);
                assert!((hz - expected).abs() <= 2.0, "{speed} {key_lock}: {hz}");
                assert_eq!(kind.rig.deck.stretched(), key_lock);
            }
        }
    }
}

#[test]
fn a_ramping_speed_while_stretched_keeps_the_position_exact() {
    for mut kind in Kind::both(&sine(4 * RATE, 1_000.0), true) {
        let mut expected = 0.0_f64;
        let mut last = f32::NAN;
        for b in 0..100 {
            let speed = if b % 2 == 0 { 1.03_f32 } else { 1.05 };
            kind.rig.deck.set_speed(speed);
            assert_eq!(kind.read().0, BUFFER);
            let start = if last.is_nan() { speed } else { last };
            for i in 0..BUFFER {
                expected += f64::from(start + (speed - start) * ((i + 1) as f32 / BUFFER as f32));
            }
            last = speed;
        }
        let at = kind.rig.deck.position() as f64 / 2.0;
        assert!((at - expected).abs() <= 1.0, "{at} against {expected}");
    }
}

#[test]
fn unity_with_key_lock_on_is_bit_exact_and_so_is_unity_after_an_excursion() {
    let track = noise(RATE, 1_234);
    for mut kind in Kind::both(&track, true) {
        for b in 0..10 {
            assert_eq!(kind.read().1, track[b * 2 * BUFFER..(b + 1) * 2 * BUFFER]);
        }
    }
    for mut kind in Kind::both(&track, false) {
        kind.rig.deck.set_speed(1.02);
        kind.read();
        kind.rig.deck.set_speed(1.0);
        kind.read(); // ramps back, leaving a fraction
        let frame = kind.rig.deck.position() as usize / 2;
        for b in 0..5 {
            let from = (frame + b * BUFFER) * 2;
            assert_eq!(kind.read().1, track[from..from + 2 * BUFFER]);
        }
    }
}

#[test]
fn toggling_key_lock_does_not_click() {
    for mut kind in Kind::both(&sine(4 * RATE, 100.0), true) {
        kind.rig.deck.set_speed(1.05);
        let mut signal = Vec::new();
        for b in 0..40 {
            if b % 4 == 0 {
                kind.rig.deck.set_key_lock(b % 8 == 0);
            }
            signal.extend(kind.left(1));
        }
        assert!(max_step(&signal) <= 0.05);
    }
}

#[test]
fn outside_the_key_lock_range_plays_as_vinyl() {
    let track = sine(4 * RATE, 1_000.0);
    for speed in [-1.0_f32, 0.3, 3.0] {
        for (mut on, mut off) in Kind::both(&track, true)
            .into_iter()
            .zip(Kind::both(&track, false))
        {
            for kind in [&mut on, &mut off] {
                kind.rig.deck.seek(4 * RATE as u64);
                kind.rig.deck.set_speed(speed);
            }
            assert_eq!(on.left(20), off.left(20), "{speed}");
        }
    }
    // Crossing the top of the range declicks like any other change of path.
    for mut kind in Kind::both(&sine(10 * RATE, 100.0), true) {
        let mut signal = Vec::new();
        for b in 0..24 {
            kind.rig
                .deck
                .set_speed(if b / 4 % 2 == 0 { 1.9 } else { 2.1 });
            signal.extend(kind.left(1));
        }
        assert!(max_step(&signal) <= 0.05);
    }
}

#[test]
fn a_seek_while_stretched_plays_from_the_target() {
    const FRAMES: usize = 200_000;
    for mut kind in Kind::both(&count(FRAMES), true) {
        kind.rig.deck.set_speed(1.05);
        kind.left(10);
        kind.rig.deck.seek(96_000 * 2);
        let signal = kind.left(1);
        for (i, &v) in signal.iter().enumerate().skip(256) {
            let expected = (96_000.0 + i as f64 * 1.05) / FRAMES as f64;
            assert!((f64::from(v) - expected).abs() <= 0.01, "frame {i}: {v}");
        }
    }
}

#[test]
fn the_end_of_the_track_while_stretched_is_a_short_read_then_nothing() {
    for mut kind in Kind::both(&sine(10_000, 1_000.0), true) {
        kind.rig.deck.seek((10_000 - 100) * 2);
        kind.rig.deck.set_speed(1.05);
        let first = kind.read().0;
        assert!(first > 0 && first < BUFFER);
        assert_eq!(kind.read().0, 0);
    }
}

#[test]
fn stem_gains_apply_while_stretched() {
    let silent = vec![0.0; 8 * RATE];
    let stems = Stems([
        sine(4 * RATE, 1_000.0),
        sine(4 * RATE, 1_500.0),
        silent.clone(),
        silent,
    ]);
    let mut rig = Rig::new();
    rig.deck.load(stems.samples() as u64);
    rig.deck.set_key_lock(true);
    rig.deck.set_stem_gain(1, 0.0);
    rig.deck.set_speed(1.08);
    let signal: Vec<f32> = (0..2 * RATE / BUFFER)
        .flat_map(|_| left(&rig.stems(&stems, BUFFER).1))
        .collect();
    let windowed = hann(&signal[RATE / 2..]);
    let kept = power(&windowed, 1_000.0).sqrt();
    let muted = power(&windowed, 1_500.0).sqrt();
    assert!(muted < 0.01 * kept);
}

#[test]
fn with_key_lock_stretching_the_stems_start_from_the_sample_just_played() {
    let track = sine(2 * RATE, 100.0);
    let stems = Stems::of(&track);
    for speed in [1.05_f32, 0.95] {
        for now in [false, true] {
            let mut rig = Rig::new();
            rig.deck.load(track.len() as u64);
            rig.deck.set_key_lock(true);
            rig.deck.set_speed(speed);
            // A quarter period past a whole number of 480-frame periods: a peak.
            let at = 5 * BUFFER + 120;
            let (written, mut out) = rig.track(&track, at);
            assert_eq!(written, at);
            if now {
                rig.switch_now(&stems);
            } else {
                rig.deck.switch_to_stems(stems.samples() as u64);
            }
            let (written, rest) = rig.stems(&stems, 5 * BUFFER);
            assert_eq!(written, 5 * BUFFER);
            out.extend(rest);
            let signal = left(&out);
            assert!(signal[at - 1].abs() > 0.3);
            assert_eq!(signal[at - 1], signal[at]);
            assert!(max_step(&signal) <= 0.05);
        }
    }
}
