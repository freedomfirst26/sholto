//! `Mixing/PeakLimiter.cs`.
#![allow(dead_code)] // Until the unit is ported.

use crate::{Samples, SetupError, fx::smooth::db_to_gain};

/// `GainStagingOptions` (the limiter's part), with its defaults.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct LimiterParams {
    pub ceiling_db: f64,
    pub lookahead_ms: f64,
    pub release_ms: f64,
}

impl Default for LimiterParams {
    fn default() -> Self {
        Self {
            ceiling_db: -1.0,
            lookahead_ms: 1.5,
            release_ms: 80.0,
        }
    }
}

impl LimiterParams {
    pub fn lookahead_frames(&self, sample_rate: u32) -> usize {
        libm::rint(self.lookahead_ms * f64::from(sample_rate) / 1000.0).max(0.0) as usize
    }
}

/// A look-ahead peak limiter on one stereo pair. `S` holds the delay line, the sliding minimum's values and the box
/// average; `I` holds the sliding minimum's frame numbers.
pub struct PeakLimiter<S, I> {
    ceiling: f32,
    lookahead: usize,
    floats: S,
    frames: I,
}

impl<S: Samples, I: AsRef<[i64]> + AsMut<[i64]>> PeakLimiter<S, I> {
    /// Delay (stereo lookahead), minimum values (lookahead + 1), box (lookahead, at least 1).
    pub fn floats_len(sample_rate: u32, params: &LimiterParams) -> usize {
        let lookahead = params.lookahead_frames(sample_rate);
        lookahead * 2 + (lookahead + 1) + lookahead.max(1)
    }

    pub fn frames_len(sample_rate: u32, params: &LimiterParams) -> usize {
        params.lookahead_frames(sample_rate) + 1
    }

    pub fn new(
        sample_rate: u32,
        params: &LimiterParams,
        mut floats: S,
        mut frames: I,
    ) -> Result<Self, SetupError> {
        if floats.as_mut().len() < Self::floats_len(sample_rate, params)
            || frames.as_mut().len() < Self::frames_len(sample_rate, params)
        {
            return Err(SetupError::MemoryTooSmall);
        }
        // To port: the release coefficient, and the box filled with ones.
        Ok(Self {
            ceiling: db_to_gain(params.ceiling_db) as f32,
            lookahead: params.lookahead_frames(sample_rate),
            floats,
            frames,
        })
    }

    pub fn latency_frames(&self) -> usize {
        self.lookahead
    }

    pub fn ceiling(&self) -> f32 {
        self.ceiling
    }

    /// Limits the pair starting at channel `offset` of interleaved `buf`, in place.
    pub fn process(&mut self, buf: &mut [f32], channels: usize, offset: usize) {
        // To port.
        let _ = (buf, channels, offset);
    }
}
