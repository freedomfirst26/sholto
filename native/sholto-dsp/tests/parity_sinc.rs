//! `SincVarispeedQualityTests.cs` (its callback-cost cases are timing, for the speed pass) and
//! `Tempo/VarispeedOptionsTests.cs`.

#[path = "../../test-harness/no_alloc.rs"]
mod no_alloc;
mod source_support;

use sholto_dsp::resample::VarispeedParams;
use sholto_dsp::source::Audio;
use source_support::{Rig, Stems};

const RATE: f64 = 48_000.0;
const BUFFER: usize = 128;
const SETTLE: usize = 1024;
const MEASURE: usize = 16_384;

fn sine(frames: usize, hz: f64) -> Vec<f32> {
    (0..frames)
        .flat_map(|i| [(0.5 * (std::f64::consts::TAU * hz * i as f64 / RATE).sin()) as f32; 2])
        .collect()
}

/// A deck over the whole track, or over the track split across all four stems.
struct Provider {
    rig: Rig,
    track: Vec<f32>,
    stems: Option<Stems>,
}

impl Provider {
    fn new(kind: &str, track: Vec<f32>) -> Self {
        let mut rig = Rig::new();
        rig.deck.load(track.len() as u64);
        let stems = (kind == "stems").then(|| {
            let quarter: Vec<f32> = track.iter().map(|s| s * 0.25).collect();
            Stems([quarter.clone(), quarter.clone(), quarter.clone(), quarter])
        });
        if let Some(stems) = &stems {
            rig.switch_now(stems);
        }
        Self { rig, track, stems }
    }

    fn read(&mut self, out: &mut [f32]) -> usize {
        let audio = match &self.stems {
            Some(stems) => Audio::Stems(stems.slices()),
            None => Audio::Track(&self.track),
        };
        self.rig.deck.read(&self.rig.kernel, audio, out)
    }
}

/// Cramer's rule for a symmetric 3x3 system.
fn solve(m: [[f64; 3]; 3], b: [f64; 3]) -> [f64; 3] {
    let det = |m: &[[f64; 3]; 3]| {
        m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1])
            - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0])
            + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0])
    };
    let whole = det(&m);
    std::array::from_fn(|column| {
        let mut swapped = m;
        for (row, value) in swapped.iter_mut().zip(b) {
            row[column] = value;
        }
        det(&swapped) / whole
    })
}

/// Fits a sine at `omega` plus DC after the settling frames: the level lost against 0.5 in dB, and SINAD in dB.
fn fit(y: &[f32], omega: f64) -> (f64, f64) {
    let mut m = [[0.0; 3]; 3];
    let mut b = [0.0; 3];
    for (i, &v) in y.iter().enumerate().skip(SETTLE) {
        let basis = [(omega * i as f64).sin(), (omega * i as f64).cos(), 1.0];
        for r in 0..3 {
            for c in 0..3 {
                m[r][c] += basis[r] * basis[c];
            }
            b[r] += f64::from(v) * basis[r];
        }
    }
    let [a, c, d] = solve(m, b);
    let (mut signal, mut residual) = (0.0, 0.0);
    for (i, &v) in y.iter().enumerate().skip(SETTLE) {
        let fitted = a * (omega * i as f64).sin() + c * (omega * i as f64).cos();
        let r = f64::from(v) - fitted - d;
        signal += fitted * fitted;
        residual += r * r;
    }
    let level = (a * a + c * c).sqrt();
    (
        20.0 * (0.5 / level).log10(),
        10.0 * (signal / residual).log10(),
    )
}

#[test]
fn a_pitched_tone_loses_under_half_a_db_and_keeps_sinad_above_80_db() {
    for kind in ["scratch", "stems"] {
        for speed in [0.94_f32, 1.000_47, 1.06] {
            for hz in [10_000.0, 12_500.0, 15_000.0] {
                let frames = ((SETTLE + MEASURE) as f64 * 1.1) as usize + 4096;
                let mut deck = Provider::new(kind, sine(frames, hz));
                deck.rig.deck.set_speed(speed);
                let mut played = Vec::new();
                let mut buffer = [0.0_f32; BUFFER * 2];
                while played.len() < SETTLE + MEASURE {
                    assert_eq!(deck.read(&mut buffer), BUFFER);
                    played.extend(buffer.iter().step_by(2));
                }
                let omega = std::f64::consts::TAU * hz * f64::from(speed) / RATE;
                let (loss, sinad) = fit(&played, omega);
                assert!(loss < 0.5, "{kind} {speed}x {hz} Hz: level loss {loss} dB");
                assert!(sinad > 80.0, "{kind} {speed}x {hz} Hz: SINAD {sinad} dB");
            }
        }
    }
}

#[test]
fn the_sinc_read_allocates_nothing() {
    for (kind, speed) in [("scratch", 1.06_f32), ("stems", 0.94), ("stems", -3.0)] {
        let mut deck = Provider::new(kind, source_support::noise(10 * 48_000, 4));
        if speed < 0.0 {
            deck.rig.deck.seek(9 * 48_000 * 2);
        }
        deck.rig.deck.set_speed(speed);
        let mut buffer = [0.0_f32; BUFFER * 2];
        deck.read(&mut buffer);
        no_alloc::run(|| {
            for _ in 0..10 {
                deck.read(&mut buffer);
            }
        });
    }
}

#[test]
fn the_varispeed_defaults_are_the_csharp_options() {
    let params = VarispeedParams::default();
    assert_eq!(params.max_speed, 8.0);
    assert_eq!((params.sinc_taps, params.sinc_phases), (32, 256));
    assert_eq!((params.sinc_cutoff, params.sinc_kaiser_beta), (0.9, 9.0));
}
