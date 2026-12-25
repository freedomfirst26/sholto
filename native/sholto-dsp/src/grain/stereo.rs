use crate::GrainSource;

/// A source over one interleaved stereo track. The slice is exactly the track, not a longer pooled buffer.
pub struct StereoGrainSource<'a> {
    interleaved: &'a [f32],
}

impl<'a> StereoGrainSource<'a> {
    pub fn new(interleaved: &'a [f32]) -> Self {
        Self { interleaved }
    }
}

impl GrainSource for StereoGrainSource<'_> {
    fn frame_count(&self) -> usize {
        self.interleaved.len() / 2
    }

    /// Any `start_frame` is safe, out to the ends of `i64`: what is outside the track is silence.
    fn read_frames(&mut self, start_frame: i64, dst: &mut [f32]) {
        let frames = (dst.len() / 2) as i64;
        let first = start_frame.max(0);
        // Wraps as the C#'s long does; a wrapped end is before `first`.
        let last = start_frame
            .wrapping_add(frames)
            .min(self.frame_count() as i64);
        dst.fill(0.0);
        if last <= first {
            return;
        }

        let lead = first.wrapping_sub(start_frame) as usize * 2;
        let count = (last - first) as usize * 2;
        let from = first as usize * 2;
        if let (Some(dst), Some(src)) = (
            dst.get_mut(lead..lead + count),
            self.interleaved.get(from..from + count),
        ) {
            dst.copy_from_slice(src);
        }
    }
}
