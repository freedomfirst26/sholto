//! `VarispeedReaderTests.cs` and `VarispeedReaderSafetyTests.cs`. The C#'s two providers are the deck source over the
//! track and over stems with the track in the drums stem.

mod parity_support;
mod source_support;

use parity_support::noise_frames;
use sholto_dsp::grain::StereoGrainSource;
use sholto_dsp::resample::{SincKernel, SincWork, VarispeedParams, sinc_read};
use sholto_dsp::source::SourceParams;
use source_support::{Rig, Stems};

const KINDS: [&str; 2] = ["scratch", "stems"];

/// One loaded deck reading either the whole track or its stems.
struct Provider {
    kind: &'static str,
    rig: Rig,
    track: Vec<f32>,
    stems: Stems,
}

impl Provider {
    fn new(kind: &'static str, track: Vec<f32>) -> Self {
        Self::with(kind, track, &SourceParams::default())
    }

    fn with(kind: &'static str, track: Vec<f32>, params: &SourceParams) -> Self {
        let stems = Stems::of(&track);
        let mut rig = Rig::with(params);
        rig.deck.load(track.len() as u64);
        if kind == "stems" {
            rig.switch_now(&stems);
        }
        Self {
            kind,
            rig,
            track,
            stems,
        }
    }

    /// Frames written and the buffer.
    fn read(&mut self, frames: usize) -> (usize, Vec<f32>) {
        if self.kind == "scratch" {
            self.rig.track(&self.track, frames)
        } else {
            self.rig.stems(&self.stems, frames)
        }
    }

    /// A read that must fill the whole buffer.
    fn full(&mut self, frames: usize) -> Vec<f32> {
        let (written, out) = self.read(frames);
        assert_eq!(written, frames, "{}", self.kind);
        out
    }
}

fn stereo(frames: usize, sample: impl Fn(usize) -> f32) -> Vec<f32> {
    (0..frames).flat_map(|f| [sample(f); 2]).collect()
}

fn sine(frames: usize, hz: f64) -> Vec<f32> {
    stereo(frames, |f| {
        (std::f64::consts::TAU * hz * f as f64 / 48_000.0).sin() as f32
    })
}

#[test]
fn a_forward_fling_of_40x_reads_at_8x() {
    for kind in KINDS {
        let mut deck = Provider::new(kind, vec![0.0; 200_000 * 2]);
        deck.rig.deck.set_speed(40.0);
        deck.full(256);
        assert_eq!(deck.rig.deck.position(), 256 * 8 * 2, "{kind}");
    }
}

#[test]
fn a_backspin_of_minus_40x_reads_at_minus_8x() {
    for kind in KINDS {
        let mut deck = Provider::new(kind, vec![0.0; 200_000 * 2]);
        deck.rig.deck.seek(100_000 * 2);
        deck.rig.deck.set_speed(-40.0);
        deck.full(256);
        assert_eq!(deck.rig.deck.position(), (100_000 - 256 * 8) * 2, "{kind}");
    }
}

#[test]
fn the_top_speed_comes_from_the_options() {
    for kind in KINDS {
        let mut params = SourceParams::default();
        params.varispeed.max_speed = 4.0;
        let mut deck = Provider::with(kind, vec![0.0; 200_000 * 2], &params);
        deck.rig.deck.set_speed(40.0);
        deck.full(256);
        assert_eq!(deck.rig.deck.position(), 256 * 4 * 2, "{kind}");
    }
}

#[test]
fn a_step_from_1x_to_8x_ramps_across_the_buffer_with_no_jump() {
    const FRAMES: usize = 256;
    for kind in KINDS {
        // Each source frame holds its own index, so every output sample is the position it came from.
        let mut deck = Provider::new(kind, stereo(20_000, |f| f as f32));
        let before = deck.full(FRAMES);
        deck.rig.deck.set_speed(8.0);
        let after = deck.full(FRAMES);
        let read: Vec<f32> = before.iter().chain(&after).step_by(2).copied().collect();
        let largest = read
            .windows(3)
            .fold(0.0_f32, |m, w| m.max(((w[2] - w[1]) - (w[1] - w[0])).abs()));
        assert!(largest < 0.05, "{kind}: step changed by {largest}");
        let first_step = read[FRAMES - 1] - read[FRAMES - 2];
        parity_support::assert_places(1.0, f64::from(first_step), 3);
        let last_step = read[read.len() - 1] - read[read.len() - 2];
        parity_support::assert_places(8.0, f64::from(last_step), 1);
        let steady = deck.full(FRAMES);
        parity_support::assert_places(8.0, f64::from(steady[2] - steady[0]), 3);
        parity_support::assert_places(8.0, f64::from(steady[0] - after[(FRAMES - 1) * 2]), 3);
    }
}

/// Mean-square level of a tone read at a steady 8x, through the deck and through two-point interpolation.
fn energy_at_8x(kind: &'static str, hz: f64) -> (f64, f64) {
    const FRAMES: usize = 2048;
    const SKIP: usize = 20;
    let source = sine(FRAMES * 8 + 64, hz);
    let mut deck = Provider::new(kind, source.clone());
    deck.rig.deck.set_speed(8.0);
    let out = deck.full(FRAMES);
    let (mut filtered, mut plain) = (0.0_f64, 0.0_f64);
    for i in SKIP..FRAMES {
        let position = i as f64 * 8.0;
        let frame = position.floor() as usize;
        let frac = (position - frame as f64) as f32;
        let (a, b) = (source[frame * 2], source[frame * 2 + 2]);
        let reference = a + frac * (b - a);
        plain += f64::from(reference * reference);
        filtered += f64::from(out[i * 2] * out[i * 2]);
    }
    let n = (FRAMES - SKIP) as f64;
    (filtered / n, plain / n)
}

#[test]
fn at_8x_a_tone_above_the_output_nyquist_is_filtered_far_below_plain_interpolation() {
    for hz in [5000.0, 7000.0] {
        for kind in KINDS {
            let (filtered, plain) = energy_at_8x(kind, hz);
            assert!(filtered < 0.1 * plain, "{kind} {hz}: {filtered} vs {plain}");
        }
    }
}

#[test]
fn at_8x_a_tone_below_the_output_nyquist_passes() {
    for kind in KINDS {
        let (filtered, plain) = energy_at_8x(kind, 200.0);
        assert!(filtered > 0.9 * plain, "{kind}: {filtered} vs {plain}");
    }
}

#[test]
fn steady_1x_reads_the_source_samples_exactly() {
    for kind in KINDS {
        let source = noise_frames(10_000, 130, 1.0);
        let mut deck = Provider::new(kind, source.clone());
        let first = deck.full(512);
        let second = deck.full(512);
        assert!(first == source[..1024], "{kind}");
        assert!(second == source[1024..2048], "{kind}");
    }
}

/// Compares 1024 output frames with the continuous sine at the read positions, to -80 dB of full scale.
fn assert_sine(
    deck: &mut Provider,
    hz: f64,
    start: f64,
    speed: f32,
    compare: impl Fn(usize, f64) -> bool,
) {
    let mut out = deck.full(512);
    out.extend(deck.full(512));
    let mut source_frame = start;
    for (of, frame) in out.chunks_exact(2).enumerate() {
        if compare(of, source_frame) {
            let expected = (std::f64::consts::TAU * hz * source_frame / 48_000.0).sin();
            for &sample in frame {
                assert!(
                    (f64::from(sample) - expected).abs() < 1e-4,
                    "{} {speed}x {hz} Hz: frame {of} at {source_frame}: {sample} vs {expected}",
                    deck.kind
                );
            }
        }
        source_frame += f64::from(speed);
    }
}

#[test]
fn a_steady_forward_speed_below_1x_reads_the_band_limited_signal_between_samples() {
    for (kind, speed, hz) in [
        ("scratch", 0.5_f32, 1000.0),
        ("stems", 0.5, 1000.0),
        ("scratch", 0.73, 1000.0),
        ("stems", 0.73, 12000.0),
        ("scratch", 0.73, 15000.0),
    ] {
        let mut deck = Provider::new(kind, sine(10_000, hz));
        deck.rig.deck.set_speed(speed);
        // The first frames' kernel reaches before the track start.
        assert_sine(&mut deck, hz, 0.0, speed, |_, at| at >= 20.0);
    }
}

#[test]
fn a_steady_reverse_speed_up_to_1x_reads_the_band_limited_signal_between_samples() {
    for (kind, speed, hz) in [
        ("scratch", -0.5_f32, 1000.0),
        ("stems", -0.5, 1000.0),
        ("scratch", -1.0, 12000.0),
        ("stems", -1.0, 15000.0),
    ] {
        let mut deck = Provider::new(kind, sine(10_000, hz));
        deck.rig.deck.seek(8_000 * 2);
        deck.rig.deck.set_speed(speed);
        // The seek declick crossfades the first 256 frames.
        assert_sine(&mut deck, hz, 8000.0, speed, |of, _| of >= 256);
    }
}

#[test]
fn a_parked_platter_holds_one_value() {
    for kind in KINDS {
        let mut deck = Provider::new(kind, noise_frames(10_000, 130, 1.0));
        deck.rig.deck.seek(5_000 * 2);
        deck.full(512);
        deck.rig.deck.set_speed(0.0);
        deck.full(512);
        let held = deck.full(512);
        assert!(held.chunks_exact(2).all(|f| f == &held[..2]), "{kind}");
        assert_ne!(held[0], 0.0, "{kind}");
    }
}

#[test]
fn a_speed_that_is_not_a_number_leaves_the_deck_playing_on_at_its_last_speed() {
    for kind in KINDS {
        let mut deck = Provider::new(kind, noise_frames(100_000, 11, 0.5));
        deck.rig.deck.set_speed(2.0);
        deck.full(960);
        deck.rig.deck.set_speed(f32::NAN);
        deck.full(960);
        assert_eq!(deck.rig.deck.position(), 960 * 2 * 2 * 2, "{kind}");
        deck.rig.deck.set_speed(0.5);
        let out = deck.full(960);
        assert!(out.iter().all(|s| s.abs() < 8.0), "{kind}");
    }
}

const TRACK_FRAMES: usize = 100_000;
const FRAMES: usize = 960;

struct Reader {
    kernel: SincKernel<Vec<f32>>,
    work: SincWork<Vec<f32>>,
    track: Vec<f32>,
}

impl Reader {
    fn new(seed: i32) -> Self {
        let params = VarispeedParams::default();
        let tables = vec![0.0; SincKernel::<Vec<f32>>::table_len(&params)];
        let window = vec![0.0; SincWork::<Vec<f32>>::window_len(&params)];
        Self {
            kernel: SincKernel::new(&params, tables).unwrap(),
            work: SincWork::new(&params, window).unwrap(),
            track: noise_frames(TRACK_FRAMES, seed, 0.5),
        }
    }

    fn read(&mut self, out: &mut [f32], from: f32, to: f32, position: &mut f64) -> usize {
        let mut source = StereoGrainSource::new(&self.track);
        let end = TRACK_FRAMES as i64 - 2;
        sinc_read(
            &self.kernel,
            &mut self.work,
            &mut source,
            out,
            FRAMES,
            from,
            to,
            0,
            FRAMES,
            position,
            end as f64,
            end,
        )
    }
}

#[test]
fn a_speed_or_position_it_cannot_read_at_is_silence() {
    let mut reader = Reader::new(12);
    for (from, to, position) in [
        (f32::NAN, 1.5, 5000.0),
        (1.5, f32::NAN, 5000.0),
        (f32::INFINITY, 1.5, 5000.0),
        (1.5, f32::NEG_INFINITY, 5000.0),
        (1e6, 1e6, 5000.0),
        (-3e9, 1.5, 5000.0),
        (f32::MAX, f32::MIN, 5000.0),
        (1.5, 1.5, f64::NAN),
        (0.5, 0.5, f64::NAN),
        (-1.5, -1.5, f64::INFINITY),
        (1.5, 1.5, f64::NEG_INFINITY),
        (-8.0, -8.0, 1e300_f64),
    ] {
        let mut out = vec![1.0_f32; FRAMES * 2];
        let mut at = position;
        assert_eq!(
            reader.read(&mut out, from, to, &mut at),
            FRAMES,
            "{from} {to} {position}"
        );
        assert!(out.iter().all(|&s| s == 0.0), "{from} {to} {position}");
        assert_eq!(at.to_bits(), position.to_bits(), "{from} {to} {position}");
    }
}

#[test]
fn any_bit_pattern_of_speed_and_position_reads_without_panicking() {
    let mut reader = Reader::new(13);
    let mut out = vec![0.0_f32; FRAMES * 2];
    let mut state = 14_u64;
    let mut random = move || {
        state ^= state << 13;
        state ^= state >> 7;
        state ^= state << 17;
        state
    };
    let speeds = [0.0_f32, 1e-40, 1.000_000_1, 1.024, 8.0, -8.0, f32::NAN];
    let positions = [
        0.0,
        -1.0,
        1e-300,
        50_000.5,
        (TRACK_FRAMES - 3) as f64,
        f64::from(i32::MAX),
        -f64::from(i32::MAX),
        f64::NAN,
    ];
    for i in 0..20_000 {
        let from = if random() % 2 == 0 {
            speeds[(random() % 7) as usize]
        } else {
            f32::from_bits((random() >> 32) as u32)
        };
        let to = speeds[(random() % 7) as usize];
        let mut at = if random() % 2 == 0 {
            positions[(random() % 8) as usize]
        } else {
            f64::from_bits(random())
        };
        let read = reader.read(&mut out, from, to, &mut at);
        assert!(
            out[..read * 2].iter().all(|s| s.abs() < 8.0),
            "case {i}: {from} {to} {at}"
        );
    }
}
