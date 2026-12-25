//! Key lock: `TimeStretch/KeyLockStretcher.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::{GrainSource, Samples, SetupError, Stretcher};

/// `KeyLockOptions` (what the sound side reads of it), with its defaults.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct KeyLockParams {
    pub window_frames: usize,
    pub search_frames: usize,
    pub correlation_decimation: usize,
    pub min_speed: f64,
    pub max_speed: f64,
}

impl Default for KeyLockParams {
    fn default() -> Self {
        Self {
            window_frames: 1536,
            search_frames: 256,
            correlation_decimation: 4,
            min_speed: 0.5,
            max_speed: 2.0,
        }
    }
}

impl KeyLockParams {
    fn hop(&self) -> usize {
        self.window_frames / 2
    }

    fn region_frames(&self) -> usize {
        2 * self.search_frames + 2 * self.correlation_decimation + self.hop()
    }
}

/// WSOLA over a [`GrainSource`]. One per deck.
pub struct KeyLockStretcher<S> {
    params: KeyLockParams,
    memory: S,
}

impl<S: Samples> KeyLockStretcher<S> {
    /// Floats of memory: window, grain (stereo), tail (stereo hop), ring (stereo hop), scratch (stereo region),
    /// mono region and reference hop.
    pub fn memory_len(params: &KeyLockParams) -> usize {
        let (window, hop, region) = (params.window_frames, params.hop(), params.region_frames());
        window + 2 * window + 2 * hop + 2 * hop + 2 * region.max(hop) + region + hop
    }

    pub fn new(params: &KeyLockParams, mut memory: S) -> Result<Self, SetupError> {
        let window = params.window_frames;
        if window < 4
            || !window.is_multiple_of(2)
            || params.correlation_decimation < 1
            || params.correlation_decimation > window / 2
        {
            return Err(SetupError::BadParameter);
        }
        if memory.as_mut().len() < Self::memory_len(params) {
            return Err(SetupError::MemoryTooSmall);
        }
        // To port: the Hann window.
        Ok(Self {
            params: *params,
            memory,
        })
    }
}

impl<S: Samples> Stretcher for KeyLockStretcher<S> {
    fn reset(&mut self) {
        // To port.
    }

    fn render(
        &mut self,
        src: &mut dyn GrainSource,
        out: &mut [f32],
        position_frames: &mut f64,
        start_speed: f32,
        end_speed: f32,
    ) -> usize {
        // To port.
        let _ = (src, out, position_frames, start_speed, end_speed);
        0
    }
}
