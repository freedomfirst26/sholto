//! The deck source at unity and off it: seeks, the end of the track, the stem sum, the handover. The cases are those
//! of the C# provider tests (ScratchSeekTests, StemMixSeekTests, StemMixSimdTests, HandoverFeedTests, and the provider
//! cases of VarispeedReaderTests and VarispeedReaderSafetyTests), plus the branches they miss.

mod source_support;

use sholto_dsp::source::SourceParams;
use source_support::*;

const FRAMES: usize = 100_000;

#[test]
fn steady_unity_copies_the_track_exactly() {
    let track = noise(RATE, 1);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    for b in 0..10 {
        let (written, out) = rig.track(&track, 960);
        assert_eq!(written, 960);
        assert_eq!(out, track[b * 1920..(b + 1) * 1920]);
    }
    assert_eq!(rig.deck.position(), 19_200);
    assert!(!rig.deck.stretched());
}

#[test]
fn a_seek_is_reported_at_once_taken_once_and_never_lost() {
    let track = vec![0.0; FRAMES * 2];
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    for i in 0..2_000_u64 {
        let target = (i * 977 % 1_500) * 128;
        rig.deck.seek(target);
        assert_eq!(rig.deck.position(), target);
        assert_eq!(rig.deck.position_exact(), target as f64);
        rig.track(&track, 64);
        rig.track(&track, 64);
        assert_eq!(rig.deck.position(), target + 256);
    }
}

#[test]
fn a_later_seek_replaces_an_earlier_one_and_is_held_to_the_track() {
    let track = count(FRAMES);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.seek(100);
    rig.deck.seek(4_001);
    assert_eq!(rig.deck.position(), 4_001);
    rig.deck.seek(u64::MAX);
    assert_eq!(rig.deck.position(), track.len() as u64);
}

#[test]
fn a_seek_fades_from_the_last_frame_over_256_frames() {
    let mut track = vec![0.25; 4_000];
    track.extend(vec![-0.5; 4_000]);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.track(&track, 100);
    rig.deck.seek(4_000);
    let (_, out) = rig.track(&track, 300);
    for (f, frame) in out.chunks_exact(2).enumerate() {
        let expected = if f < 256 {
            let t = 1.0_f32 - (256 - f) as f32 / 256.0;
            0.25_f32 + (-0.5_f32 - 0.25) * t
        } else {
            -0.5
        };
        assert_eq!(frame, [expected, expected], "frame {f}");
    }
}

/// The C#'s oddity, kept (oddities.md): a fade cut by the end of a buffer goes on with the same ramp, but from the last
/// frame it put out instead of the last one before the seek, which steps.
#[test]
fn a_seek_fade_over_two_buffers_goes_on_from_its_own_last_frame() {
    let mut track = vec![0.25; 4_000];
    track.extend(vec![-0.5; 4_000]);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.track(&track, 100);
    rig.deck.seek(4_000);
    let (_, first) = rig.track(&track, 100);
    let (_, second) = rig.track(&track, 200);
    let out: Vec<f32> = first.into_iter().chain(second).collect();
    for (f, frame) in out.chunks_exact(2).enumerate() {
        let expected = if f < 256 {
            let t = 1.0_f32 - (256 - f) as f32 / 256.0;
            let from = if f < 100 { 0.25_f32 } else { out[198] };
            from + (-0.5_f32 - from) * t
        } else {
            -0.5
        };
        assert_eq!(frame, [expected, expected], "frame {f}");
    }
}

#[test]
fn the_end_of_the_track_is_a_short_read_then_nothing() {
    let track = count(1_000);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.seek(1_800);
    let (written, out) = rig.track(&track, 512);
    assert_eq!(written, 100);
    assert!(out[200..].iter().all(|&s| s == 0.0));
    assert_eq!(rig.track(&track, 512).0, 0);
    assert_eq!(rig.deck.position(), 2_000);

    // The stems stop in the same place.
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.seek(1_800);
    assert_eq!(rig.stems(&stems, 512).0, 100);
    assert_eq!(rig.stems(&stems, 512).0, 0);
    assert_eq!(rig.deck.position(), 2_000);
}

/// Source frames under test, frames read first (so the read starts part way in).
const LENGTHS: [(usize, usize); 9] = [
    (1, 0),
    (7, 0),
    (8, 0),
    (513, 0),
    (1024, 0),
    (1, 3),
    (7, 5),
    (513, 3),
    (1031, 1),
];

#[test]
fn the_unity_stem_sum_matches_the_scalar_sum_bit_for_bit() {
    // Values over several orders of magnitude, so the order of the adds decides the rounding.
    let stems = Stems([1, 3, 5, 7].map(|seed| {
        let scale = [1e-4_f32, 1e-2, 1.0, 10.0];
        noise(4_096, seed)
            .into_iter()
            .enumerate()
            .map(|(i, v)| v * scale[(i * seed as usize) % 4])
            .collect()
    }));
    for gains in [[1.0_f32; 4], [0.3, 1.7, 0.0001, 0.9]] {
        for (frames, skip) in LENGTHS {
            let mut rig = Rig::new();
            rig.deck.load(stems.samples() as u64);
            for (stem, gain) in gains.into_iter().enumerate() {
                rig.deck.set_stem_gain(stem, gain);
            }
            if skip > 0 {
                rig.stems(&stems, skip);
            }
            let (written, out) = rig.stems(&stems, frames);
            assert_eq!(written, frames);
            let [a, b, c, d] = stems.slices();
            for (i, sample) in out.iter().enumerate() {
                let k = skip * 2 + i;
                let expected =
                    a[k] * gains[0] + b[k] * gains[1] + c[k] * gains[2] + d[k] * gains[3];
                assert_eq!(
                    sample.to_bits(),
                    expected.to_bits(),
                    "sample {i} of {frames}"
                );
            }
        }
    }
}

#[test]
fn a_stem_number_past_the_last_is_the_last() {
    let stems = Stems([0.1_f32, 0.2, 0.3, 0.4].map(|v| vec![v; 200]));
    let mut rig = Rig::new();
    rig.deck.load(200);
    rig.deck.set_stem_gain(99, 0.0);
    let (_, out) = rig.stems(&stems, 10);
    assert_eq!(out[0], 0.1_f32 + 0.2 * 1.0 + 0.3 * 1.0 + 0.4 * 0.0);
}

#[test]
fn the_stems_take_over_at_the_exact_sample_with_no_gap_or_fade() {
    let track: Vec<f32> = (0..RATE * 2)
        .map(|i| (i % 977) as f32 / 977.0 - 0.5)
        .collect();
    let stems = Stems::of(&track);
    for now in [false, true] {
        let mut rig = Rig::new();
        rig.deck.load(track.len() as u64);
        let (first, mut output) = rig.track(&track, 500);
        assert_eq!(first, 500);
        if now {
            rig.switch_now(&stems);
        } else {
            rig.deck.switch_to_stems(stems.samples() as u64);
        }
        assert_eq!(rig.deck.position(), 1_000);
        let (second, rest) = rig.stems(&stems, 1_500);
        assert_eq!(second, 1_500);
        output.extend(rest);
        assert_eq!(output, track[..4_000], "now = {now}");
    }
}

#[test]
fn a_seek_not_yet_taken_crosses_the_handover_without_a_fade() {
    let track = count(FRAMES);
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.track(&track, 960);
    rig.deck.seek(5_001);
    rig.deck.switch_to_stems(stems.samples() as u64);
    assert_eq!(rig.deck.position(), 5_001);
    let (_, out) = rig.stems(&stems, 100);
    // Rounded down to a frame.
    assert_eq!(out, track[5_000..5_200]);
}

#[test]
fn gains_set_before_the_handover_belong_to_the_stems_and_new_stems_start_at_unity() {
    let track = vec![0.5; 8_000];
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.track(&track, 10);
    rig.deck.set_stem_gain(0, 0.0);
    rig.deck.switch_to_stems(stems.samples() as u64);
    assert_eq!(rig.stems(&stems, 10).1, vec![0.0; 20]);
    // Stems replacing stems are a new provider: every stem at 1.
    rig.deck.switch_to_stems(stems.samples() as u64);
    assert_eq!(rig.stems(&stems, 10).1, vec![0.5; 20]);
}

#[test]
fn a_load_starts_again_from_the_top() {
    let track = count(FRAMES);
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.set_stem_gain(0, 0.0);
    rig.set_loop(&stems, 0, 200);
    rig.deck.seek(8_000);
    rig.deck.switch_to_stems(stems.samples() as u64);
    rig.deck.load(track.len() as u64);
    assert_eq!(rig.deck.position(), 0);
    assert_eq!(rig.stems(&stems, 500).1, track[..1_000]);
}

#[test]
fn a_forward_fling_of_40x_reads_at_8x_and_a_backspin_at_minus_8x() {
    let track = noise(FRAMES, 2);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.set_speed(40.0);
    assert_eq!(rig.track(&track, 960).0, 960);
    assert_eq!(rig.deck.position(), 960 * 8 * 2);

    rig.deck.load(track.len() as u64);
    rig.deck.seek(100_000);
    rig.deck.set_speed(-40.0);
    assert_eq!(rig.track(&track, 960).0, 960);
    assert_eq!(rig.deck.position(), 100_000 - 960 * 8 * 2);
}

#[test]
fn the_top_speed_comes_from_the_options() {
    let track = noise(FRAMES, 3);
    let mut params = SourceParams::default();
    params.varispeed.max_speed = 4.0;
    let mut rig = Rig::with(&params);
    rig.deck.load(track.len() as u64);
    rig.deck.set_speed(40.0);
    rig.track(&track, 960);
    assert_eq!(rig.deck.position(), 960 * 4 * 2);
}

#[test]
fn a_speed_that_is_not_a_number_leaves_the_deck_at_its_last_speed() {
    let track = noise(FRAMES, 4);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.set_speed(2.0);
    rig.track(&track, 960);
    rig.deck.set_speed(f32::NAN);
    assert_eq!(rig.track(&track, 960).0, 960);
    assert_eq!(rig.deck.position(), 960 * 2 * 2 * 2);
}

#[test]
fn reverse_past_the_start_is_silence_pinned_at_zero_and_never_short() {
    let track = noise(FRAMES, 5);
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.seek(1_200);
    rig.deck.set_speed(-8.0);
    for _ in 0..3 {
        assert_eq!(rig.track(&track, 960).0, 960);
    }
    assert_eq!(rig.deck.position(), 0);
    assert_eq!(rig.track(&track, 960).1, vec![0.0; 1_920]);
    for _ in 0..3 {
        assert_eq!(rig.stems(&stems, 960).0, 960);
    }
    assert_eq!(rig.deck.position(), 0);
}

#[test]
fn a_parked_platter_holds_one_value() {
    let track = noise(FRAMES, 6);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    rig.deck.seek(20_000);
    rig.deck.set_speed(0.0);
    rig.track(&track, 960); // the seek's fade
    let (written, out) = rig.track(&track, 960);
    assert_eq!(written, 960);
    assert!(out.chunks_exact(2).all(|frame| frame == &out[..2]));
    assert_eq!(rig.deck.position(), 20_000);
}

#[test]
fn a_fling_off_the_end_then_normal_speed_is_the_end_of_the_track() {
    let track = noise(FRAMES, 7);
    let stems = Stems::of(&track);
    for on_stems in [false, true] {
        let mut rig = Rig::new();
        rig.deck.load(track.len() as u64);
        let read = |rig: &mut Rig| {
            if on_stems {
                rig.stems(&stems, 960).0
            } else {
                rig.track(&track, 960).0
            }
        };
        rig.deck.seek(((FRAMES - 3 - 8 * 100) * 2) as u64);
        rig.deck.set_speed(8.0);
        let first = read(&mut rig);
        assert!(first > 0 && first < 960);
        read(&mut rig);
        rig.deck.set_speed(1.0);
        read(&mut rig); // the ramp back to 1x
        assert_eq!(read(&mut rig), 0);
        assert!(rig.deck.position() <= (FRAMES * 2 + 16) as u64);
    }
}

/// VarispeedReaderSafetyTests' two decks, on one thread: whatever is pressed, in whatever order, a read gives sound.
#[test]
fn a_deck_survives_scratches_pauses_and_handovers() {
    let track = noise(FRAMES, 8);
    let stems = Stems::of(&track);
    let mut rig = Rig::new();
    rig.deck.load(track.len() as u64);
    let mut on_stems = false;
    let mut state = 16_u64;
    let mut random = move |n: u64| {
        state ^= state << 13;
        state ^= state >> 7;
        state ^= state << 17;
        state % n
    };
    for _ in 0..4_000 {
        match random(8) {
            0 => {
                rig.deck.set_speed(1.024);
                rig.deck.set_key_lock(true);
            }
            1 => rig.deck.seek(random(FRAMES as u64) * 2),
            2 => rig.deck.set_speed(1.0),
            3 => {
                rig.deck.switch_to_stems(stems.samples() as u64);
                on_stems = true;
            }
            _ => {
                rig.deck.set_key_lock(false);
                rig.deck.set_speed(random(24_000) as f32 / 1_000.0 - 12.0);
            }
        }
        let (written, out) = if on_stems {
            rig.stems(&stems, 960)
        } else {
            rig.track(&track, 960)
        };
        assert!(out[..written * 2].iter().all(|s| s.abs() < 8.0));
    }
}
