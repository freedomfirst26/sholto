//! The seek declick: `Stems/StemFadeIn.cs`, which `ScratchDataProvider.ApplyFadeIn` repeats. Fading in from zero
//! would click where the fade starts, so the fade runs from the last frame played into the new audio.

const FADE_FRAMES: usize = 256;

#[derive(Default)]
pub(super) struct FadeIn {
    remaining: usize,
    /// The last frame played. `HandoverFeed` keeps the same pair, so this is also what a handover continues from.
    last_left: f32,
    last_right: f32,
}

impl FadeIn {
    /// Fade over the next 256 frames.
    pub(super) fn arm(&mut self) {
        self.remaining = FADE_FRAMES;
    }

    /// Drops an unfinished fade and keeps the last frame: the new provider of a handover.
    pub(super) fn disarm(&mut self) {
        self.remaining = 0;
    }

    /// Crossfades from the last frame into `samples` while armed, and remembers where `samples` ended.
    pub(super) fn apply(&mut self, samples: &mut [f32]) {
        let (last_left, last_right) = (self.last_left, self.last_right);
        for frame in samples.chunks_exact_mut(2) {
            if self.remaining == 0 {
                break;
            }
            let t = 1.0_f32 - self.remaining as f32 / FADE_FRAMES as f32;
            if let [left, right] = frame {
                *left = last_left + (*left - last_left) * t;
                *right = last_right + (*right - last_right) * t;
            }
            self.remaining -= 1;
        }
        if let Some(&[left, right]) = samples.chunks_exact(2).last() {
            self.last_left = left;
            self.last_right = right;
        }
    }
}
