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

    fn read_frames(&mut self, start_frame: i64, dst: &mut [f32]) {
        // To port.
        let _ = start_frame;
        dst.fill(0.0);
    }
}
