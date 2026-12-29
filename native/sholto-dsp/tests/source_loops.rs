//! Loop wraps, the carry back into a loop and the wrap crossfade (LoopHoldsPlayheadMatrixTests, the provider cases of
//! the loop tests, and the branches they miss).

mod source_support;

use sholto_dsp::source::LoopBounds;
use source_support::*;

const FADE: usize = 256;

/// `value` in every sample of the drums stem up to `split` samples, `after` from there on.
fn step_stems(samples: usize, split: usize, value: f32, after: f32) -> Stems {
    let mut drums = vec![value; split];
    drums.resize(samples, after);
    Stems::of(&drums)
}

#[test]
fn a_wrap_fades_from_the_audio_past_loop_out() {
    let stems = step_stems(40_000, 4_000, 0.25, -0.5);
    let mut rig = Rig::new();
    rig.deck.load(40_000);
    rig.set_loop(&stems, 2_000, 4_000);
    rig.deck.seek(2_000);
    rig.stems(&stems, 1_000); // the seek's fade, up to the seam
    assert_eq!(rig.deck.position(), 2_000);
    let (written, out) = rig.stems(&stems, 500);
    assert_eq!(written, 500);
    for (f, frame) in out.chunks_exact(2).enumerate() {
        let expected = if f < FADE {
            let ramp = f as f32 * (1.0_f32 / FADE as f32);
            -0.5_f32 * (1.0 - ramp) + 0.25 * ramp
        } else {
            0.25
        };
        assert_eq!(frame, [expected, expected], "frame {f}");
    }
}

#[test]
fn a_stem_muted_stays_muted_across_the_seam_and_a_loop_without_a_tail_just_wraps() {
    let stems = step_stems(40_000, 4_000, 0.25, -0.5);
    let mut rig = Rig::new();
    rig.deck.load(40_000);
    rig.set_loop(&stems, 2_000, 4_000);
    rig.deck.set_stem_gain(0, 0.0);
    rig.deck.seek(2_000);
    assert!(rig.stems(&stems, 3_000).1.iter().all(|&s| s == 0.0));

    let mut rig = Rig::new();
    rig.deck.load(40_000);
    rig.deck.set_loop(Some(LoopBounds {
        start: 2_000,
        end: 4_000,
    }));
    rig.deck.seek(2_000);
    rig.stems(&stems, 1_000);
    assert_eq!(rig.stems(&stems, 500).1, vec![0.25; 1_000]);
}

#[test]
fn a_loop_shorter_than_a_buffer_wraps_many_times_in_one_read() {
    let track = count(20_000);
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.set_loop(Some(LoopBounds {
        start: 2_000,
        end: 2_080,
    }));
    rig.deck.seek(2_000);
    rig.stems(&stems, 300);
    let (written, out) = rig.stems(&stems, 1_000);
    assert_eq!(written, 1_000);
    for (f, frame) in out.chunks_exact(2).enumerate() {
        let source = 1_000 + (300 + f) % 40;
        assert_eq!(frame, &track[source * 2..source * 2 + 2], "frame {f}");
    }
}

#[test]
fn a_tail_built_while_one_is_fading_does_not_change_the_ramp() {
    let stems = step_stems(40_000, 4_000, 0.25, -0.5);
    let other = step_stems(40_000, 0, 0.0, 0.9);
    let play = |rebuild: bool| {
        let mut rig = Rig::new();
        rig.deck.load(40_000);
        rig.set_loop(&stems, 2_000, 4_000);
        rig.deck.seek(2_000);
        rig.stems(&stems, 1_000);
        let mut out = rig.stems(&stems, 100).1;
        if rebuild {
            for _ in 0..8 {
                rig.deck.build_loop_tail(other.slices(), 4_000);
            }
        }
        out.extend(rig.stems(&stems, 400).1);
        out
    };
    assert_eq!(play(true), play(false));
}

#[test]
fn a_loop_ahead_of_the_playhead_engages_on_arrival() {
    let track = count(20_000);
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.set_loop(Some(LoopBounds {
        start: 3_000,
        end: 5_000,
    }));
    assert_eq!(rig.stems(&stems, 1_500).1, track[..3_000]);
    for _ in 0..20 {
        assert_eq!(rig.stems(&stems, 700).0, 700);
    }
    assert!((3_000..5_000).contains(&rig.deck.position()));
}

#[test]
fn halving_past_the_new_loop_out_keeps_the_phase() {
    let track = count(FADE * 1_000);
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.set_loop(&stems, 20_000, 100_000);
    rig.deck.seek(20_000);
    rig.stems(&stems, 30_100);
    assert_eq!(rig.deck.position(), 80_200);
    rig.set_loop(&stems, 20_000, 40_000);
    rig.stems(&stems, 0);
    // 60_200 past loop-in is 200 into its fourth period.
    assert_eq!(rig.deck.position(), 20_200);
}

/// Halving three times, halving inside the new length, and a seek past loop-out, with Key lock off and on.
#[test]
fn the_playhead_stays_inside_the_loop() {
    let track = sine(4 * RATE, 100.0);
    let stems = Stems::of(&track);
    for (key_lock, speed) in [
        (false, 1.0),
        (false, 1.05),
        (true, 1.05),
        (true, 0.95),
        (false, 8.0),
    ] {
        let mut rig = Rig::new();
        rig.deck.load(track.len() as u64);
        rig.deck.set_key_lock(key_lock);
        rig.deck.set_speed(speed);
        let start = 96_000_u64;
        let mut length = 192_000_u64;
        rig.set_loop(&stems, start, start + length);
        rig.deck.seek(start);
        for halving in 0..4 {
            for _ in 0..150 {
                assert_eq!(rig.stems(&stems, 960).0, 960);
                let position = rig.deck.position();
                assert!(
                    (start..start + length).contains(&position),
                    "{key_lock} {speed} after {halving} halvings: {position}"
                );
            }
            length /= 2;
            rig.set_loop(&stems, start, start + length);
        }
        rig.deck.seek(start + length + 5_000);
        rig.stems(&stems, 960);
        assert!((start..start + length).contains(&rig.deck.position()));
    }
}

#[test]
fn a_loop_with_no_length_is_no_loop() {
    let track = count(20_000);
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.set_loop(Some(LoopBounds {
        start: 2_000,
        end: 2_000,
    }));
    assert_eq!(rig.stems(&stems, 3_000).1, track[..6_000]);
}

#[test]
fn a_wrap_while_stretched_is_continuous() {
    let track = sine(4 * RATE, 100.0);
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    let start = RATE as u64 * 2;
    let end = (RATE as u64 + 12_345) * 2;
    rig.deck.set_key_lock(true);
    rig.set_loop(&stems, start, end);
    rig.deck.seek(start);
    rig.deck.set_speed(1.05);
    let mut signal = Vec::new();
    for _ in 0..(5.5_f64 * 12_345.0 / 1.05 / 960.0).ceil() as usize {
        signal.extend(left(&rig.stems(&stems, 960).1));
        assert!((start..end).contains(&rig.deck.position()));
    }
    assert!(rig.deck.stretched());
    assert!(max_step(&signal) <= 0.05);
}
