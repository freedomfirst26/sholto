//! The sound side of `Decks/LoopOptionsTests.cs` and `LoopHoldsPlayheadMatrixTests.cs`. Which region a pad or a halving
//! asks for is decided in C# (`DeckLooping`); here the regions are those of that scenario: a 4-bar loop at 175 BPM with
//! loop-in on the downbeat at 9.65 s.

mod parity_support;
mod source_support;

use parity_support::DotNetRandom;
use sholto_dsp::source::SourceParams;
use source_support::{Rig, Stems};

const RATE: f64 = 48_000.0;
const BUFFER: usize = 512;
const LOOP_IN: u64 = 463_200 * 2;

/// The length in interleaved samples of `beats` beats at 175 BPM, in whole frames.
fn beats(beats: f64) -> u64 {
    (beats * 60.0 / 175.0 * RATE).round_ties_even() as u64 * 2
}

/// Thirty seconds of quiet noise in every stem, and a deck playing them from `seconds`.
fn start(seconds: f64, key_lock: bool, speed: f32) -> (Rig, Stems) {
    let samples = (30.0 * RATE) as usize * 2;
    let mut rng = DotNetRandom::new(7);
    let stems = Stems(std::array::from_fn(|_| {
        (0..samples)
            .map(|_| (rng.next_double() - 0.5) as f32 * 0.25)
            .collect()
    }));
    let mut rig = Rig::new();
    rig.deck.load(stems.samples() as u64);
    rig.switch_now(&stems);
    rig.deck.set_key_lock(key_lock);
    rig.deck.set_speed(speed);
    rig.deck.seek((seconds * RATE) as u64 * 2);
    rig.stems(&stems, BUFFER);
    (rig, stems)
}

fn render(rig: &mut Rig, stems: &Stems, seconds: f64) {
    for _ in 0..(seconds * RATE / BUFFER as f64).ceil() as usize {
        rig.stems(stems, BUFFER);
    }
}

/// Ten seconds on, the playhead has reached the loop and never left it.
fn assert_stays_inside(rig: &mut Rig, stems: &Stems, end: u64, case: &str) {
    let mut entered = false;
    for i in 0..(10.0 * RATE / BUFFER as f64) as usize {
        assert_eq!(rig.stems(stems, BUFFER).0, BUFFER, "{case}");
        let position = rig.deck.position();
        if (LOOP_IN..end).contains(&position) {
            entered = true;
        } else {
            assert!(
                !entered && position < end,
                "{case}: {position} outside the loop after buffer {i}"
            );
        }
    }
    assert!(entered, "{case}: the playhead never reached the loop");
}

const CASES: [(bool, f32); 4] = [(true, 0.98), (false, 0.98), (true, 1.0), (false, 1.0)];

#[test]
fn halving_a_loop_three_times_keeps_the_playhead_inside_it() {
    for (key_lock, speed) in CASES {
        let (mut rig, stems) = start(10.0, key_lock, speed);
        let mut length = beats(16.0);
        rig.set_loop(&stems, LOOP_IN, LOOP_IN + length);
        for _ in 0..3 {
            render(&mut rig, &stems, 0.3);
            length /= 2;
            rig.set_loop(&stems, LOOP_IN, LOOP_IN + length);
        }
        let case = format!("{key_lock} {speed}");
        assert_stays_inside(&mut rig, &stems, LOOP_IN + length, &case);
    }
}

#[test]
fn a_four_bar_loop_keeps_the_playhead_inside_it() {
    for (key_lock, speed) in CASES {
        let (mut rig, stems) = start(10.0, key_lock, speed);
        let end = LOOP_IN + beats(16.0);
        rig.set_loop(&stems, LOOP_IN, end);
        assert_stays_inside(&mut rig, &stems, end, &format!("{key_lock} {speed}"));
    }
}

#[test]
fn halving_while_still_inside_the_new_length_keeps_the_playhead_inside_it() {
    for (key_lock, speed) in CASES {
        let (mut rig, stems) = start(9.95, key_lock, speed);
        let mut length = beats(16.0);
        rig.set_loop(&stems, LOOP_IN, LOOP_IN + length);
        for _ in 0..3 {
            length /= 2;
            rig.set_loop(&stems, LOOP_IN, LOOP_IN + length);
        }
        let case = format!("{key_lock} {speed}");
        assert_stays_inside(&mut rig, &stems, LOOP_IN + length, &case);
    }
}

#[test]
fn a_seek_past_loop_out_is_carried_back_into_the_loop() {
    for (key_lock, speed) in CASES {
        let (mut rig, stems) = start(10.0, key_lock, speed);
        let end = LOOP_IN + beats(2.0);
        rig.set_loop(&stems, LOOP_IN, end);
        render(&mut rig, &stems, 0.2);
        rig.deck.seek(end + 48_000 / 4 * 2);
        assert_stays_inside(&mut rig, &stems, end, &format!("{key_lock} {speed}"));
    }
}

#[test]
fn halving_past_the_new_loop_out_keeps_the_phase_within_the_loop() {
    let (mut rig, stems) = start(10.0, false, 1.0);
    rig.set_loop(&stems, LOOP_IN, LOOP_IN + beats(16.0));
    render(&mut rig, &stems, 1.0);
    let before = rig.deck.position();
    let length = beats(2.0);
    rig.set_loop(&stems, LOOP_IN, LOOP_IN + length);
    rig.stems(&stems, BUFFER);
    let expected = LOOP_IN + (before + BUFFER as u64 * 2 - LOOP_IN) % length;
    assert_eq!(rig.deck.position(), expected);
}

#[test]
fn the_loop_seam_fades_over_256_frames() {
    assert_eq!(SourceParams::default().loop_fade_frames(), 256);
}
