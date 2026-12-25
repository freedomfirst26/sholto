#![allow(dead_code)] // Until the unit is ported.

use crate::GrainSource;

/// The gain-weighted mix of the four stems, and the loop grains read through.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct StemMix {
    /// Drums, vocals, bass, other.
    pub gains: [f32; 4],
    pub looping: bool,
    pub loop_start_frame: i64,
    /// Exclusive.
    pub loop_end_frame: i64,
    pub fade_frames: i64,
}

impl Default for StemMix {
    fn default() -> Self {
        Self {
            gains: [1.0; 4],
            looping: false,
            loop_start_frame: 0,
            loop_end_frame: 0,
            fade_frames: 0,
        }
    }
}

/// A source over the four stems of a track. Built afresh for each buffer; it holds nothing but borrows.
pub struct StemGrainSource<'a> {
    stems: [&'a [f32]; 4],
    mix: StemMix,
}

impl<'a> StemGrainSource<'a> {
    /// The length is the shortest stem's.
    pub fn new(stems: [&'a [f32]; 4]) -> Self {
        Self {
            stems,
            mix: StemMix::default(),
        }
    }

    /// `SetMix`: a loop with no length is no loop, and the fade is no longer than the loop.
    pub fn set_mix(&mut self, mix: StemMix) {
        // To port: the normalisation in SetMix.
        self.mix = mix;
    }
}

impl GrainSource for StemGrainSource<'_> {
    fn frame_count(&self) -> usize {
        self.stems.iter().map(|s| s.len()).min().unwrap_or(0) / 2
    }

    fn read_frames(&mut self, start_frame: i64, dst: &mut [f32]) {
        // To port.
        let _ = start_frame;
        dst.fill(0.0);
    }
}
