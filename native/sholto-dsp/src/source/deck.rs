#![allow(dead_code)] // Until the unit is ported.

use crate::resample::{SincKernel, SincWork};
use crate::{Samples, SetupError, Stretcher};

use super::{Audio, LOOP_TAILS, LoopBounds, STEM_COUNT, SourceParams};

/// One deck's playhead and everything that reads at it: the track or the stems, varispeed, key lock, seek declick and
/// loop wrap. All on the sound thread: orders are applied between reads.
pub struct DeckSource<T, W, M> {
    params: SourceParams,
    stretcher: T,
    work: SincWork<W>,
    loop_tails: M,
}

impl<T: Stretcher, W: Samples, M: Samples> DeckSource<T, W, M> {
    /// Floats of memory for the loop tails.
    pub fn loop_tails_len(params: &SourceParams) -> usize {
        LOOP_TAILS * STEM_COUNT * params.loop_fade_frames() * 2
    }

    pub fn new(
        params: &SourceParams,
        stretcher: T,
        work: SincWork<W>,
        mut loop_tails: M,
    ) -> Result<Self, SetupError> {
        if loop_tails.as_mut().len() < Self::loop_tails_len(params) {
            return Err(SetupError::MemoryTooSmall);
        }
        Ok(Self {
            params: *params,
            stretcher,
            work,
            loop_tails,
        })
    }

    /// A new track of `length` interleaved samples: what a new provider is in C#. Position 0, no loop, every stem at 1.
    /// Speed and key lock are kept.
    pub fn load(&mut self, length: u64) {
        // To port.
        let _ = length;
    }

    /// The handover from the track to its stems (`HandoverFeed` and `StartAt`): the next read takes `Audio::Stems`,
    /// from where the track had reached (a seek not yet taken included), fading from the last frame played.
    pub fn switch_to_stems(&mut self, length: u64) {
        // To port.
        let _ = length;
    }

    /// Fills interleaved `out` and returns the frames written; samples past them are left as they were. Zero frames
    /// for a non-empty `out` is the end of the track.
    pub fn read<K: AsRef<[f32]>>(
        &mut self,
        kernel: &SincKernel<K>,
        audio: Audio<'_>,
        out: &mut [f32],
    ) -> usize {
        // To port.
        let _ = (kernel, audio, out);
        0
    }

    /// Takes effect at the top of the next read; [`DeckSource::position`] reports it at once.
    pub fn seek(&mut self, sample: u64) {
        // To port.
        let _ = sample;
    }

    /// Interleaved-sample position; a seek not yet taken is reported as the position.
    pub fn position(&self) -> u64 {
        0
    }

    /// The fractional interleaved-sample position, for the state block. Reports a pending seek the same way.
    pub fn position_exact(&self) -> f64 {
        0.0
    }

    /// Not-a-number is ignored.
    pub fn set_speed(&mut self, speed: f32) {
        let _ = speed;
    }

    pub fn set_key_lock(&mut self, on: bool) {
        let _ = on;
    }

    pub fn set_stem_gain(&mut self, stem: usize, gain: f32) {
        let _ = (stem, gain);
    }

    pub fn set_loop(&mut self, bounds: Option<LoopBounds>) {
        let _ = bounds;
    }

    /// `BuildLoopTail`: copies the audio just past `loop_end` into the pool. Call before [`DeckSource::set_loop`] with a
    /// new end.
    pub fn build_loop_tail(&mut self, stems: [&[f32]; STEM_COUNT], loop_end: u64) {
        let _ = (stems, loop_end);
    }

    /// Whether the last read took the key lock path.
    pub fn stretched(&self) -> bool {
        false
    }
}
