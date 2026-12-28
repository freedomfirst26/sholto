//! What the deck source tests share: a deck over real units with owned memory, and test signals. Positions are in
//! interleaved samples, as everywhere in the deck source.
#![allow(dead_code)] // Each test binary uses its own part.

use sholto_dsp::resample::{SincKernel, SincWork};
use sholto_dsp::source::{Audio, DeckSource, LoopBounds, SourceParams};
use sholto_dsp::stretch::KeyLockStretcher;

pub type Deck = DeckSource<KeyLockStretcher<Vec<f32>>, Vec<f32>, Vec<f32>>;

pub const RATE: usize = 48_000;

pub struct Rig {
    pub deck: Deck,
    pub kernel: SincKernel<Vec<f32>>,
}

impl Rig {
    pub fn new() -> Self {
        Self::with(&SourceParams::default())
    }

    pub fn with(params: &SourceParams) -> Self {
        let kernel_len = SincKernel::<Vec<f32>>::table_len(&params.varispeed);
        let work_len = SincWork::<Vec<f32>>::window_len(&params.varispeed);
        let stretch_len = KeyLockStretcher::<Vec<f32>>::memory_len(&params.key_lock);
        let stretcher = KeyLockStretcher::new(&params.key_lock, vec![0.0; stretch_len]).unwrap();
        let work = SincWork::new(&params.varispeed, vec![0.0; work_len]).unwrap();
        let tails = vec![0.0; Deck::loop_tails_len(params)];
        Self {
            deck: Deck::new(params, stretcher, work, tails).unwrap(),
            kernel: SincKernel::new(&params.varispeed, vec![0.0; kernel_len]).unwrap(),
        }
    }

    /// Reads `frames` of the track into a fresh buffer: the frames written and the whole buffer.
    pub fn track(&mut self, track: &[f32], frames: usize) -> (usize, Vec<f32>) {
        let mut out = vec![0.0; frames * 2];
        let written = self.deck.read(&self.kernel, Audio::Track(track), &mut out);
        (written, out)
    }

    /// As [`Rig::track`], over stems.
    pub fn stems(&mut self, stems: &Stems, frames: usize) -> (usize, Vec<f32>) {
        let mut out = vec![0.0; frames * 2];
        let written = self
            .deck
            .read(&self.kernel, Audio::Stems(stems.slices()), &mut out);
        (written, out)
    }

    /// The handover of a deck that is not playing.
    pub fn switch_now(&mut self, stems: &Stems) {
        self.deck.switch_to_stems(stems.samples() as u64);
        let written = self
            .deck
            .read(&self.kernel, Audio::Stems(stems.slices()), &mut []);
        assert_eq!(written, 0);
    }

    pub fn set_loop(&mut self, stems: &Stems, start: u64, end: u64) {
        self.deck.build_loop_tail(stems.slices(), end);
        self.deck.set_loop(Some(LoopBounds { start, end }));
    }
}

pub struct Stems(pub [Vec<f32>; 4]);

impl Stems {
    /// The track in the drums stem, the others silent.
    pub fn of(track: &[f32]) -> Self {
        let silent = vec![0.0; track.len()];
        Self([track.to_vec(), silent.clone(), silent.clone(), silent])
    }

    pub fn samples(&self) -> usize {
        self.0.iter().map(Vec::len).min().unwrap()
    }

    pub fn slices(&self) -> [&[f32]; 4] {
        let [a, b, c, d] = &self.0;
        [a, b, c, d]
    }
}

/// A frame number in both channels, scaled to stay small: every frame is different.
pub fn count(frames: usize) -> Vec<f32> {
    (0..frames)
        .flat_map(|f| {
            let v = f as f32 / frames as f32;
            [v, v]
        })
        .collect()
}

pub fn sine(frames: usize, hz: f64) -> Vec<f32> {
    (0..frames)
        .flat_map(|f| {
            let v = (0.5 * (2.0 * std::f64::consts::PI * hz * f as f64 / RATE as f64).sin()) as f32;
            [v, v]
        })
        .collect()
}

/// Repeatable noise in [-0.5, 0.5).
pub fn noise(frames: usize, seed: u64) -> Vec<f32> {
    let mut state = seed | 1;
    (0..frames * 2)
        .map(|_| {
            state ^= state << 13;
            state ^= state >> 7;
            state ^= state << 17;
            (state % 100_000) as f32 / 100_000.0 - 0.5
        })
        .collect()
}

pub fn left(samples: &[f32]) -> Vec<f32> {
    samples.iter().step_by(2).copied().collect()
}

pub fn max_step(signal: &[f32]) -> f32 {
    signal
        .windows(2)
        .map(|w| (w[1] - w[0]).abs())
        .fold(0.0, f32::max)
}
