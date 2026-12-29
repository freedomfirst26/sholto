//! Key lock's branches, checked through what it asks of its source.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;

use sholto_dsp::stretch::{KeyLockParams, KeyLockStretcher};
use sholto_dsp::{GrainSource, SetupError, Stretcher};

const WINDOW: usize = 64;
const HOP: usize = WINDOW / 2;
const SEARCH: usize = 8;
const STEP: usize = 2;
const REGION: usize = 2 * SEARCH + 2 * STEP + HOP;

/// A source over a generated signal that notes every read, without allocating while it renders.
struct Recorder {
    frames: usize,
    signal: fn(i64) -> f32,
    reads: Vec<(i64, usize)>,
}

impl Recorder {
    fn new(frames: usize, signal: fn(i64) -> f32) -> Self {
        Self {
            frames,
            signal,
            reads: Vec::with_capacity(512),
        }
    }
}

impl GrainSource for Recorder {
    fn frame_count(&self) -> usize {
        self.frames
    }

    fn read_frames(&mut self, start_frame: i64, dst: &mut [f32]) {
        self.reads.push((start_frame, dst.len() / 2));
        for (n, frame) in dst.chunks_exact_mut(2).enumerate() {
            let at = start_frame.saturating_add(n as i64);
            let inside = at >= 0 && at < self.frames as i64;
            frame.fill(if inside { (self.signal)(at) } else { 0.0 });
        }
    }
}

fn noise(frame: i64) -> f32 {
    let x = (frame as u32).wrapping_mul(2_654_435_761);
    ((x ^ (x >> 15)) >> 8) as f32 / 16_777_216.0 - 0.5
}

fn constant(_: i64) -> f32 {
    0.5
}

fn silence(_: i64) -> f32 {
    0.0
}

fn params() -> KeyLockParams {
    KeyLockParams {
        window_frames: WINDOW,
        search_frames: SEARCH,
        correlation_decimation: STEP,
        ..KeyLockParams::default()
    }
}

fn stretcher() -> KeyLockStretcher<Vec<f32>> {
    let params = params();
    // Not zeroed: lent memory may hold anything.
    let memory = vec![f32::NAN; KeyLockStretcher::<Vec<f32>>::memory_len(&params)];
    KeyLockStretcher::new(&params, memory).unwrap()
}

#[test]
fn the_defaults_are_the_csharp_options() {
    assert_eq!(
        KeyLockParams::default(),
        KeyLockParams {
            window_frames: 1536,
            search_frames: 256,
            correlation_decimation: 4,
            min_speed: 0.5,
            max_speed: 2.0,
        }
    );
}

#[test]
fn bad_options_and_short_memory_are_refused() {
    for (window, decimation) in [(2, 1), (65, 1), (64, 0), (64, 33)] {
        let bad = KeyLockParams {
            window_frames: window,
            correlation_decimation: decimation,
            ..params()
        };
        let got = KeyLockStretcher::new(&bad, vec![0.0_f32; 4096]).err();
        assert_eq!(got, Some(SetupError::BadParameter), "{window} {decimation}");
    }
    let short = KeyLockStretcher::<Vec<f32>>::memory_len(&params()) - 1;
    let got = KeyLockStretcher::new(&params(), vec![0.0_f32; short]).err();
    assert_eq!(got, Some(SetupError::MemoryTooSmall));
}

#[test]
fn nothing_is_read_at_or_past_the_end_or_into_no_room() {
    let mut key_lock = stretcher();
    let mut out = [7.0_f32; 16];
    for (frames, position, room) in [
        (100, 99.0, 16),
        (100, 500.0, 16),
        (100, f64::INFINITY, 16),
        (100, 0.0, 1),
        (0, 0.0, 16),
    ] {
        let mut source = Recorder::new(frames, noise);
        let mut at = position;
        assert_eq!(
            key_lock.render(&mut source, &mut out[..room], &mut at, 1.0, 1.0),
            0
        );
        assert_eq!(at, position);
        assert!(source.reads.is_empty());
    }
    assert_eq!(out, [7.0_f32; 16]);
}

#[test]
fn the_render_stops_on_the_frame_that_reaches_the_end() {
    let mut source = Recorder::new(100, noise);
    let mut out = [7.0_f32; 40];
    let mut position = 89.0;
    let written = stretcher().render(&mut source, &mut out, &mut position, 1.0, 1.0);
    assert_eq!((written, position), (10, 99.0));
    assert!(out[20..].iter().all(|&v| v == 7.0));
}

#[test]
fn at_1x_the_output_is_the_source() {
    let mut source = Recorder::new(10_000, noise);
    let mut out = vec![0.0_f32; 2 * 10 * HOP];
    let mut position = 100.0;
    let written = stretcher().render(&mut source, &mut out, &mut position, 1.0, 1.0);
    assert_eq!(written, 10 * HOP);
    for (n, frame) in out.chunks_exact(2).enumerate() {
        let want = noise(100 + n as i64);
        assert!(
            (frame[0] - want).abs() < 1e-6 && (frame[1] - want).abs() < 1e-6,
            "frame {n}"
        );
    }
}

#[test]
fn equal_scores_keep_the_first_candidate() {
    let mut source = Recorder::new(10_000, constant);
    let mut out = [0.0_f32; 2 * (HOP + 1)];
    let mut position = 1000.0;
    stretcher().render(&mut source, &mut out, &mut position, 1.0, 1.0);
    let nominal = 1000 + HOP as i64;
    let chosen = nominal - (SEARCH + STEP) as i64;
    assert_eq!(
        source.reads,
        [
            (1000, WINDOW),
            (nominal, HOP),
            (chosen, REGION),
            (chosen, WINDOW),
        ]
    );
}

#[test]
fn silence_is_not_searched_and_the_playhead_rounds_to_even() {
    for (position, nominal) in [(100.5, 100), (101.5, 102)] {
        let mut source = Recorder::new(10_000, silence);
        let mut out = [1.0_f32; 2 * (HOP + 1)];
        let mut at = position;
        stretcher().render(&mut source, &mut out, &mut at, 0.0, 0.0);
        assert_eq!(
            source.reads,
            [
                (nominal, WINDOW),
                (nominal + HOP as i64, HOP),
                (nominal, WINDOW)
            ]
        );
        assert!(out.iter().all(|&v| v == 0.0));
    }
}

#[test]
fn reset_takes_the_next_grain_from_the_playhead() {
    let mut key_lock = stretcher();
    let mut source = Recorder::new(10_000, noise);
    let mut out = [0.0_f32; 10];
    let mut position = 100.0;
    key_lock.render(&mut source, &mut out, &mut position, 1.0, 1.0);
    key_lock.reset();
    source.reads.clear();
    position = 5000.0;
    key_lock.render(&mut source, &mut out, &mut position, 1.0, 1.0);
    assert_eq!(source.reads, [(5000, WINDOW)]);
    assert_eq!(out[0], noise(5000));
}

#[test]
fn a_not_a_number_playhead_renders_from_frame_zero_and_stays() {
    let mut source = Recorder::new(10_000, noise);
    let mut out = [0.0_f32; 2 * (HOP + 1)];
    let mut position = f64::NAN;
    let written = stretcher().render(&mut source, &mut out, &mut position, 1.0, 1.0);
    assert_eq!(written, HOP + 1);
    assert!(position.is_nan());
    assert_eq!(source.reads.first(), Some(&(0, WINDOW)));
}

#[test]
fn a_not_a_number_speed_poisons_the_playhead_without_panicking() {
    let mut source = Recorder::new(10_000, noise);
    let mut out = [0.0_f32; 2 * (2 * HOP)];
    let mut position = 100.0;
    let written = stretcher().render(&mut source, &mut out, &mut position, f32::NAN, 1.0);
    assert_eq!(written, 2 * HOP);
    assert!(position.is_nan());
}

#[test]
fn a_playhead_at_minus_infinity_never_has_a_previous_grain() {
    let mut source = Recorder::new(10_000, noise);
    let mut out = [0.0_f32; 2 * (HOP + 1)];
    let mut position = f64::NEG_INFINITY;
    stretcher().render(&mut source, &mut out, &mut position, 1.0, 1.0);
    assert_eq!(source.reads, [(i64::MIN, WINDOW), (i64::MIN, WINDOW)]);
}

#[test]
fn rendering_does_not_allocate() {
    let mut key_lock = stretcher();
    let mut source = Recorder::new(10_000, noise);
    let mut out = vec![0.0_f32; 2048];
    let mut position = 100.0;
    no_alloc::run(|| {
        key_lock.render(&mut source, &mut out, &mut position, 0.8, 1.6);
        key_lock.reset();
        key_lock.render(&mut source, &mut out, &mut position, 1.6, 0.8);
    });
    assert!(source.reads.len() <= 512);
}
