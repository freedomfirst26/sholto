//! `Effects/EffectOutputStage.cs`: the wet/dry mix and the reset fade around one effect.
#![allow(dead_code)] // Until the unit is ported.

use crate::{Effect, Samples, SetupError};

/// Frames of dry signal kept at a time.
pub const SCRATCH_FRAMES: usize = 256;

pub struct OutputStage<S> {
    sample_rate: u32,
    dry: S,
}

impl<S: Samples> OutputStage<S> {
    pub fn scratch_len(channels: usize) -> usize {
        SCRATCH_FRAMES * channels.max(1)
    }

    pub fn new(sample_rate: u32, channels: usize, mut dry: S) -> Result<Self, SetupError> {
        if dry.as_mut().len() < Self::scratch_len(channels) {
            return Err(SetupError::MemoryTooSmall);
        }
        Ok(Self { sample_rate, dry })
    }

    /// Held to 0..1; not-a-number is ignored.
    pub fn set_mix(&mut self, value: f64) {
        // To port.
        let _ = value;
    }

    /// Fade out, reset the effect's state, fade back in.
    pub fn request_reset(&mut self) {
        // To port.
    }

    pub fn process(&mut self, buf: &mut [f32], channels: usize, dsp: &mut dyn Effect) {
        // To port.
        dsp.process(buf, channels);
    }
}
