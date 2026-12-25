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
        let length = mix.loop_end_frame.saturating_sub(mix.loop_start_frame);
        self.mix = StemMix {
            looping: mix.looping && mix.loop_end_frame > mix.loop_start_frame,
            fade_frames: mix.fade_frames.min(length).max(0),
            ..mix
        };
    }

    /// The gain-weighted stem sum of the frames from `first`, silence outside the stems.
    fn mix_run(&self, first: i64, dst: &mut [f32]) {
        let frames = (dst.len() / 2) as i64;
        let from = first.max(0);
        // Wraps as the C#'s long does; a wrapped end is before `from`.
        let to = first.wrapping_add(frames).min(self.frame_count() as i64);
        dst.fill(0.0);
        if to <= from {
            return;
        }

        let lead = from.wrapping_sub(first) as usize * 2;
        let count = (to - from) as usize * 2;
        let offset = from as usize * 2;
        let [s0, s1, s2, s3] = self.stems;
        let (Some(dst), Some(a0), Some(a1), Some(a2), Some(a3)) = (
            dst.get_mut(lead..lead + count),
            s0.get(offset..offset + count),
            s1.get(offset..offset + count),
            s2.get(offset..offset + count),
            s3.get(offset..offset + count),
        ) else {
            return;
        };
        let [g0, g1, g2, g3] = self.mix.gains;
        // The C# runs this in vectors and then a tail; both are these operations, sample by sample.
        for ((((d, a0), a1), a2), a3) in dst.iter_mut().zip(a0).zip(a1).zip(a2).zip(a3) {
            *d = a0 * g0 + a1 * g1 + a2 * g2 + a3 * g3;
        }
    }

    /// The frames just after a seam: the natural continuation past loop-out fades out while the audio from loop-in
    /// (`mapped`, `k` frames after the seam) fades in.
    fn seam_run(&self, mapped: i64, k: i64, dst: &mut [f32]) {
        let inv_fade = 1.0 / self.mix.fade_frames as f32;
        for (j, frame) in dst.chunks_exact_mut(2).enumerate() {
            let j = j as i64;
            let t = k.wrapping_add(j) as f32 * inv_fade;
            let fresh = mapped.wrapping_add(j);
            let tail = self.mix.loop_end_frame.wrapping_add(k).wrapping_add(j);
            for (channel, sample) in frame.iter_mut().enumerate() {
                *sample =
                    self.mix_one(fresh, channel) * t + self.mix_one(tail, channel) * (1.0 - t);
            }
        }
    }

    /// One channel of one frame of the gain-weighted stem sum; silence outside the stems.
    fn mix_one(&self, frame: i64, channel: usize) -> f32 {
        if frame < 0 || frame >= self.frame_count() as i64 {
            return 0.0;
        }
        let index = frame as usize * 2 + channel;
        let at = |stem: &[f32]| stem.get(index).copied().unwrap_or(0.0);
        let [s0, s1, s2, s3] = self.stems;
        let [g0, g1, g2, g3] = self.mix.gains;
        at(s0) * g0 + at(s1) * g1 + at(s2) * g2 + at(s3) * g3
    }
}

impl GrainSource for StemGrainSource<'_> {
    fn frame_count(&self) -> usize {
        self.stems.iter().map(|s| s.len()).min().unwrap_or(0) / 2
    }

    /// While a loop is set, a frame at or past loop-out is mapped back by whole loop periods, so grains read straight
    /// through the loop; the first `fade_frames` after each seam blend the track's continuation past loop-out into the
    /// audio from loop-in.
    ///
    /// Any `start_frame` is safe, out to the ends of `i64`.
    fn read_frames(&mut self, start_frame: i64, dst: &mut [f32]) {
        let StemMix {
            looping,
            loop_start_frame,
            loop_end_frame,
            fade_frames,
            ..
        } = self.mix;
        let frames = dst.len() / 2;
        let mut done = 0;
        while done < frames {
            let f = start_frame.wrapping_add(done as i64);
            let remaining = (frames - done) as i64;
            // The run to do next: where it starts reading, how long it is, and whether it is in a seam's fade.
            let (from, run, seam) = if !looping || f < loop_end_frame {
                // Straight source: up to loop-out when looping (and still before it), otherwise to the end.
                let run = if looping {
                    // Saturates far before the track, where the C#'s subtraction would wrap and throw.
                    remaining.min(loop_end_frame.saturating_sub(f))
                } else {
                    remaining
                };
                (f, run, None)
            } else {
                // Past loop-out: map back by whole periods; k frames after the seam. A loop has a length above 0.
                let period = loop_end_frame.saturating_sub(loop_start_frame);
                let k = f.saturating_sub(loop_end_frame) % period;
                let mapped = loop_start_frame.wrapping_add(k);
                if k < fade_frames {
                    (mapped, remaining.min(fade_frames - k), Some(k))
                } else {
                    (mapped, remaining.min(period - k), None)
                }
            };
            let run = run as usize;
            let Some(slice) = dst.get_mut(done * 2..(done + run) * 2) else {
                return;
            };
            match seam {
                Some(k) => self.seam_run(from, k, slice),
                None => self.mix_run(from, slice),
            }
            done += run;
        }
    }
}
