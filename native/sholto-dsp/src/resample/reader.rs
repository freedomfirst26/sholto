#![allow(dead_code)] // Until the unit is ported.

use crate::{GrainSource, Samples, SetupError};

use super::{SincKernel, VarispeedParams};

/// Output frames filtered per source window.
pub const BLOCK_FRAMES: usize = 256;

/// One reader's work buffers. One per deck.
pub struct SincWork<S> {
    /// The window is sized for reads up to this speed.
    max_speed: f32,
    /// Window frames.
    capacity: usize,
    positions: [f64; BLOCK_FRAMES],
    steps: [f32; BLOCK_FRAMES],
    /// interleaved (capacity * 2), left (capacity), right (capacity).
    window: S,
}

impl<S: Samples> SincWork<S> {
    /// Floats of memory [`SincWork::new`] needs.
    pub fn window_len(params: &VarispeedParams) -> usize {
        Self::capacity_for(params) * 4
    }

    pub fn new(params: &VarispeedParams, mut window: S) -> Result<Self, SetupError> {
        if !params.max_speed.is_finite() {
            return Err(SetupError::BadParameter);
        }
        if window.as_mut().len() < Self::window_len(params) {
            return Err(SetupError::MemoryTooSmall);
        }
        Ok(Self {
            max_speed: libm::fabs(params.max_speed).max(1.0) as f32,
            capacity: Self::capacity_for(params),
            positions: [0.0; BLOCK_FRAMES],
            steps: [0.0; BLOCK_FRAMES],
            window,
        })
    }

    fn capacity_for(params: &VarispeedParams) -> usize {
        let taps = params.taps();
        let max_speed = libm::fabs(params.max_speed).max(1.0);
        libm::ceil((BLOCK_FRAMES + taps + 2) as f64 * max_speed) as usize + taps + 8
    }
}

/// `PolyphaseSincReader.Read`: fills up to `max_frames` frames of interleaved `out` from `src`, advancing `src_frame`,
/// with the speed ramping over `ramp_frames` of which this call starts at `ramp_offset`. Returns the frames written.
/// Never panics: a speed or position it cannot read at gives silence and leaves the position alone.
#[allow(clippy::too_many_arguments)]
pub fn sinc_read<K: AsRef<[f32]>, W: Samples>(
    kernel: &SincKernel<K>,
    work: &mut SincWork<W>,
    src: &mut dyn GrainSource,
    out: &mut [f32],
    max_frames: usize,
    start_speed: f32,
    end_speed: f32,
    ramp_offset: usize,
    ramp_frames: usize,
    src_frame: &mut f64,
    boundary_frame: f64,
    max_src_frame: i64,
) -> usize {
    // To port.
    let _ = (kernel, work, src, out, max_frames, start_speed, end_speed);
    let _ = (
        ramp_offset,
        ramp_frames,
        src_frame,
        boundary_frame,
        max_src_frame,
    );
    0
}
