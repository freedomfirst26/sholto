//! A deck's source: `Scratching/ScratchDataProvider.cs`, `Stems/StemMixDataProvider.cs` with its loop and fade
//! helpers, and `Output/HandoverFeed.cs`.
mod deck;
mod fade_in;
mod loop_crossfade;
mod loop_tails;
mod stem_sum;

pub use deck::DeckSource;

use crate::resample::VarispeedParams;
use crate::stretch::KeyLockParams;

pub const STEM_COUNT: usize = 4;

/// Loop tails kept at once, so capturing one never allocates.
pub const LOOP_TAILS: usize = 4;

/// The audio a deck is playing, lent for one call. Interleaved stereo, each slice exactly as long as its track.
#[derive(Clone, Copy, Debug)]
pub enum Audio<'a> {
    Track(&'a [f32]),
    /// Drums, vocals, bass, other.
    Stems([&'a [f32]; STEM_COUNT]),
}

/// A loop in interleaved-sample units.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct LoopBounds {
    pub start: u64,
    pub end: u64,
}

/// What the C# providers read from their options.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct SourceParams {
    pub varispeed: VarispeedParams,
    pub key_lock: KeyLockParams,
    /// `LoopOptions.FadeMs`.
    pub loop_fade_ms: f64,
}

impl Default for SourceParams {
    fn default() -> Self {
        Self {
            varispeed: VarispeedParams::default(),
            key_lock: KeyLockParams::default(),
            loop_fade_ms: 256.0 / 48.0,
        }
    }
}

impl SourceParams {
    /// Crossfade length at the loop wrap: 48 frames per ms, held to 24..4800.
    pub fn loop_fade_frames(&self) -> usize {
        ((self.loop_fade_ms * 48.0 + 1e-6) as usize).clamp(24, 4800)
    }
}
