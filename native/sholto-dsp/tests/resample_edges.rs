//! Branches of the varispeed read that need no vectors.
#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod resample_support;

use resample_support::noise;
use sholto_dsp::SetupError;
use sholto_dsp::grain::StereoGrainSource;
use sholto_dsp::resample::{BLOCK_FRAMES, SincKernel, SincWork, VarispeedParams, sinc_read};

struct Rig {
    kernel: SincKernel<Vec<f32>>,
    work: SincWork<Vec<f32>>,
    track: Vec<f32>,
}

impl Rig {
    fn new() -> Self {
        let params = VarispeedParams::default();
        let tables = vec![0.0; SincKernel::<Vec<f32>>::table_len(&params)];
        let window = vec![0.0; SincWork::<Vec<f32>>::window_len(&params)];
        Self {
            kernel: SincKernel::new(&params, tables).expect("kernel"),
            work: SincWork::new(&params, window).expect("work"),
            track: noise(4000, 1),
        }
    }

    fn read(
        &mut self,
        out: &mut [f32],
        frames: usize,
        speeds: (f32, f32),
        ramp: (usize, usize),
        position: &mut f64,
    ) -> usize {
        let mut source = StereoGrainSource::new(&self.track);
        let end = (self.track.len() / 2) as i64 - 2;
        sinc_read(
            &self.kernel,
            &mut self.work,
            &mut source,
            out,
            frames,
            speeds.0,
            speeds.1,
            ramp.0,
            ramp.1,
            position,
            end as f64,
            end,
        )
    }
}

#[test]
fn a_speed_or_position_it_cannot_read_at_is_silence_and_stays_put() {
    let mut rig = Rig::new();
    for (speeds, start) in [
        ((f32::NAN, 1.0), 100.0),
        ((1.0, f32::INFINITY), 100.0),
        ((8.5, 1.0), 100.0),
        ((1.0, 1.0), f64::NAN),
        ((1.0, 1.0), 1e12),
    ] {
        let mut out = [9.0_f32; 200];
        let mut position = start;
        assert_eq!(rig.read(&mut out, 64, speeds, (0, 64), &mut position), 64);
        assert_eq!(position.to_bits(), f64::to_bits(start));
        assert!(out[..128].iter().all(|&s| s == 0.0));
        assert!(out[128..].iter().all(|&s| s == 9.0));
    }
}

#[test]
fn it_never_writes_past_a_short_buffer() {
    let mut rig = Rig::new();
    let mut out = [0.0_f32; 101];
    let mut position = 100.0;
    assert_eq!(
        rig.read(&mut out, 500, (1.0, 1.0), (0, 500), &mut position),
        50
    );
    assert_eq!(position, 150.0);
}

#[test]
fn a_ramp_run_far_past_its_end_is_silence_not_a_hang() {
    let mut rig = Rig::new();
    let mut out = vec![9.0_f32; 128];
    let mut position = 100.0;
    let written = rig.read(&mut out, 64, (0.0, 8.0), (1_000_000, 1), &mut position);
    assert_eq!(written, 64);
    assert!(out.iter().all(|&s| s == 0.0));
}

#[test]
fn a_ramp_of_no_length_does_not_panic() {
    let mut rig = Rig::new();
    for speeds in [(1.0, 1.0), (1.0, 2.0), (2.0, -1.0)] {
        let mut out = [0.0_f32; 64];
        let mut position = 100.0;
        rig.read(&mut out, 32, speeds, (0, 0), &mut position);
    }
}

#[test]
fn one_read_split_in_two_is_the_same_as_one() {
    let mut rig = Rig::new();
    let frames = BLOCK_FRAMES * 3 + 5;
    let mut whole = vec![0.0_f32; frames * 2];
    let mut split = vec![0.0_f32; frames * 2];
    let (mut a, mut b) = (300.25, 300.25);
    rig.read(&mut whole, frames, (-2.0, 3.0), (0, frames), &mut a);
    let (head, tail) = split.split_at_mut(200);
    rig.read(head, 100, (-2.0, 3.0), (0, frames), &mut b);
    rig.read(tail, frames - 100, (-2.0, 3.0), (100, frames), &mut b);
    assert_eq!(a.to_bits(), b.to_bits());
    // The window each block reads differs, so positions inside it may round differently.
    assert!(whole.iter().zip(&split).all(|(x, y)| (x - y).abs() < 1e-5));
}

#[test]
fn memory_that_is_too_small_is_refused() {
    let params = VarispeedParams::default();
    let mut short = vec![0.0_f32; SincKernel::<Vec<f32>>::table_len(&params) - 1];
    assert_eq!(
        SincKernel::new(&params, &mut short[..]).err(),
        Some(SetupError::MemoryTooSmall)
    );
    let mut short = vec![0.0_f32; SincWork::<Vec<f32>>::window_len(&params) - 1];
    assert_eq!(
        SincWork::new(&params, &mut short[..]).err(),
        Some(SetupError::MemoryTooSmall)
    );
    let endless = VarispeedParams {
        max_speed: f64::INFINITY,
        ..params
    };
    assert_eq!(
        SincWork::new(&endless, &mut short[..]).err(),
        Some(SetupError::BadParameter)
    );
}

#[test]
fn reading_allocates_nothing() {
    let mut rig = Rig::new();
    let mut out = vec![0.0_f32; 1024];
    let mut position = 500.0;
    no_alloc::run(|| {
        for speed in [1.0, 0.5, -1.0, 4.0, -8.0] {
            rig.read(&mut out, 512, (speed, speed), (0, 512), &mut position);
        }
    });
}
