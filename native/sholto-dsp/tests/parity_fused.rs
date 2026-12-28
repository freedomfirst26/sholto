//! `Characterisation/FusedMultiplyAddTests.cs`: the reader rounds every multiply and every add on its own.

mod parity_support;

use parity_support::noise_frames;
use sholto_dsp::grain::StereoGrainSource;
use sholto_dsp::resample::{SincKernel, SincWork, VarispeedParams, sinc_read};

const FRAMES: usize = 512;
const START: f64 = 1000.25;
const SOURCE_FRAMES: usize = 20_000;
const LANES: usize = 8;

/// A lane-by-lane twin of the reader at a steady speed, well inside the source (`ScalarSincRead`).
struct Twin<'a> {
    kernel: &'a SincKernel<Vec<f32>>,
    source: &'a [f32],
    fused: bool,
}

impl Twin<'_> {
    #[allow(clippy::disallowed_methods)] // The fused twin is what the reader must not be.
    fn multiply_add(&self, a: f32, b: f32, c: f32) -> f32 {
        if self.fused {
            a.mul_add(b, c)
        } else {
            a * b + c
        }
    }

    fn sum(x: [f32; LANES]) -> f32 {
        ((x[0] + x[1]) + (x[2] + x[3])) + ((x[4] + x[5]) + (x[6] + x[7]))
    }

    fn read(&self, speed: f32) -> Vec<f32> {
        let mut out = vec![0.0; FRAMES * 2];
        let mut position = START;
        for frame in out.chunks_exact_mut(2) {
            let width = speed.abs();
            if width <= 1.0 {
                self.frame(position, frame);
            } else {
                self.stretched(position, width, frame);
            }
            position = (position + f64::from(speed)).max(0.0);
        }
        out
    }

    fn frame(&self, position: f64, out: &mut [f32]) {
        let (taps, phases) = (self.kernel.taps(), self.kernel.phases());
        let i0 = position.floor() as i64;
        let scaled = (position - i0 as f64) as f32 * phases as f32;
        let p = (scaled as usize).min(phases - 1);
        let t = scaled - p as f32;
        let first = (i0 - taps as i64 / 2 + 1) as usize;
        let (mut left, mut right) = ([0.0; LANES], [0.0; LANES]);
        for k in 0..taps {
            let (row, lane) = (p * taps + k, k % LANES);
            let weight =
                self.multiply_add(self.kernel.row_deltas()[row], t, self.kernel.rows()[row]);
            left[lane] = self.multiply_add(weight, self.source[(first + k) * 2], left[lane]);
            right[lane] = self.multiply_add(weight, self.source[(first + k) * 2 + 1], right[lane]);
        }
        out[0] = Self::sum(left);
        out[1] = Self::sum(right);
    }

    fn stretched(&self, position: f64, width: f32, out: &mut [f32]) {
        let (taps, phases) = (self.kernel.taps(), self.kernel.phases());
        let fine = self.kernel.fine();
        let half = taps / 2;
        let extent = half as f32 * width;
        let first = (position - f64::from(extent)).floor() as i64 + 1;
        let last = (position + f64::from(extent)).floor() as i64;
        let count = (last - first + LANES as i64) as usize / LANES * LANES;
        let per_frame = phases as f32 / width;
        let x0 = ((first as f64 - position) * f64::from(per_frame)) as f32 + (half * phases) as f32;
        let fine_last = (fine.len() - 2) as f32;
        let (mut weights, mut left, mut right) = ([0.0; LANES], [0.0; LANES], [0.0; LANES]);
        for k in 0..count {
            let lane = k % LANES;
            let block = k - lane;
            let x = self
                .multiply_add(lane as f32, per_frame, x0 + block as f32 * per_frame)
                .max(0.0)
                .min(fine_last);
            let j = x as usize;
            let w = self.multiply_add(x - j as f32, fine[j + 1] - fine[j], fine[j]);
            let at = (first as usize + k) * 2;
            weights[lane] += w;
            left[lane] = self.multiply_add(w, self.source[at], left[lane]);
            right[lane] = self.multiply_add(w, self.source[at + 1], right[lane]);
        }
        let total = Self::sum(weights);
        let scale = if total != 0.0 { 1.0 / total } else { 0.0 };
        out[0] = Self::sum(left) * scale;
        out[1] = Self::sum(right) * scale;
    }
}

#[test]
fn the_reader_matches_the_unfused_twin_and_not_the_fused_one() {
    let params = VarispeedParams::default();
    let tables = vec![0.0; SincKernel::<Vec<f32>>::table_len(&params)];
    let kernel = SincKernel::new(&params, tables).unwrap();
    let window = vec![0.0; SincWork::<Vec<f32>>::window_len(&params)];
    let mut work = SincWork::new(&params, window).unwrap();
    let source = noise_frames(SOURCE_FRAMES, 7, 1.0);
    let bits = |x: &[f32]| x.iter().map(|v| v.to_bits()).collect::<Vec<_>>();

    for speed in [0.97_f32, 1.0001, -0.5, 2.5, -1.5] {
        let mut out = vec![0.0; FRAMES * 2];
        let mut position = START;
        let end = SOURCE_FRAMES as i64 - 2;
        let written = sinc_read(
            &kernel,
            &mut work,
            &mut StereoGrainSource::new(&source),
            &mut out,
            FRAMES,
            speed,
            speed,
            0,
            FRAMES,
            &mut position,
            end as f64,
            end,
        );
        assert_eq!(written, FRAMES, "{speed}");
        let twin = |fused| {
            Twin {
                kernel: &kernel,
                source: &source,
                fused,
            }
            .read(speed)
        };
        assert!(
            bits(&twin(false)) == bits(&out),
            "{speed}: not the unfused twin"
        );
        assert!(
            bits(&twin(true)) != bits(&out),
            "{speed}: equal to the fused twin"
        );
    }
}
