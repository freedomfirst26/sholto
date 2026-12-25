//! Branches of the grain sources that need no vectors.
#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;

use sholto_dsp::GrainSource;
use sholto_dsp::grain::{StemGrainSource, StemMix, StereoGrainSource};

/// Start frames at and near the ends of `i64`: a playhead of minus infinity or a huge one.
const EXTREMES: [i64; 8] = [
    i64::MIN,
    i64::MIN + 1,
    i64::MIN + 100,
    -100,
    100,
    i64::MAX - 100,
    i64::MAX - 1,
    i64::MAX,
];

/// Ten frames: frame n is (n, -n).
fn ramp() -> Vec<f32> {
    (0..10).flat_map(|n| [n as f32, -(n as f32)]).collect()
}

fn left(source: &mut dyn GrainSource, start: i64, frames: usize) -> Vec<f32> {
    let mut out = vec![9.0; frames * 2];
    source.read_frames(start, &mut out);
    out.iter().step_by(2).copied().collect()
}

#[test]
fn outside_the_track_is_silence() {
    let track = ramp();
    let mut source = StereoGrainSource::new(&track);
    assert_eq!(left(&mut source, -2, 4), [0.0, 0.0, 0.0, 1.0]);
    assert_eq!(left(&mut source, 8, 4), [8.0, 9.0, 0.0, 0.0]);
    for start in EXTREMES {
        assert_eq!(left(&mut source, start, 4), [0.0; 4], "{start}");
    }
}

#[test]
fn stems_take_any_start_frame() {
    let track = ramp();
    let mut source = StemGrainSource::new([&track, &track, &track, &track]);
    for start in EXTREMES {
        assert_eq!(left(&mut source, start, 4), [0.0; 4], "{start}");
    }

    source.set_mix(StemMix {
        gains: [1.0, 0.0, 0.0, 0.0],
        looping: true,
        loop_start_frame: 2,
        loop_end_frame: 6,
        fade_frames: 0,
    });
    // Before the track is still silence; anything past loop-out is inside the loop.
    for start in [i64::MIN, i64::MIN + 1, -100] {
        assert_eq!(left(&mut source, start, 4), [0.0; 4], "{start}");
    }
    for start in [100_i64, i64::MAX - 100] {
        let first = 2 + (start - 6) % 4;
        let expected: Vec<f32> = (0..4).map(|j| (2 + (first - 2 + j) % 4) as f32).collect();
        assert_eq!(left(&mut source, start, 4), expected, "{start}");
    }
    // The run to loop-out is read whole; only the frame after it is counted from past the top of i64, as the C#'s long
    // does.
    assert_eq!(left(&mut source, i64::MAX, 4), [3.0, 4.0, 5.0, 0.0]);
}

#[test]
fn a_loop_is_read_straight_through_with_a_crossfaded_seam() {
    let track = ramp();
    let mut source = StemGrainSource::new([&track, &track, &track, &track]);
    let mix = StemMix {
        gains: [1.0, 0.0, 0.0, 0.0],
        looping: true,
        loop_start_frame: 2,
        loop_end_frame: 6,
        fade_frames: 2,
    };
    source.set_mix(mix);
    // At the seam: all tail (6), then half each of 3 and 7, then straight on.
    assert_eq!(
        left(&mut source, 4, 8),
        [4.0, 5.0, 6.0, 5.0, 4.0, 5.0, 6.0, 5.0]
    );

    source.set_mix(StemMix {
        fade_frames: 0,
        ..mix
    });
    assert_eq!(left(&mut source, 4, 6), [4.0, 5.0, 2.0, 3.0, 4.0, 5.0]);

    // No length, no loop.
    source.set_mix(StemMix {
        loop_end_frame: 2,
        ..mix
    });
    assert_eq!(left(&mut source, 8, 4), [8.0, 9.0, 0.0, 0.0]);
}

#[test]
fn the_shortest_stem_sets_the_length() {
    let track = ramp();
    let mut source = StemGrainSource::new([&track, &track[..6], &track, &track]);
    assert_eq!(source.frame_count(), 3);
    assert_eq!(left(&mut source, 1, 3), [4.0, 8.0, 0.0]);
}

#[test]
fn reading_allocates_nothing() {
    let track = ramp();
    let mut stereo = StereoGrainSource::new(&track);
    let mut stems = StemGrainSource::new([&track, &track, &track, &track]);
    stems.set_mix(StemMix {
        looping: true,
        loop_end_frame: 8,
        fade_frames: 4,
        ..StemMix::default()
    });
    let mut out = [0.0_f32; 64];
    no_alloc::run(|| {
        stereo.read_frames(-3, &mut out);
        stems.read_frames(5, &mut out);
    });
}
