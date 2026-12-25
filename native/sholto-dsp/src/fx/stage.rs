//! `Effects/EffectOutputStage.cs`: the wet/dry mix and the reset fade around one effect.

use crate::maths::{maxf, minf};
use crate::{Effect, Samples, SetupError};

/// Frames of dry signal kept at a time.
pub const SCRATCH_FRAMES: usize = 256;

pub struct OutputStage<S> {
    dry: S,
    /// The part of `dry` in use: `scratch_len` of the channels given to `new`.
    dry_len: usize,
    ramp_frames: usize,
    reset_pending: bool,
    fade_stage: FadeStage,
    fade: f32,
    mix_target: f32,
    mix: f32,
    mix_skipping: bool,
}

#[derive(Clone, Copy, PartialEq, Eq)]
enum FadeStage {
    Normal,
    FadingOut,
    FadingIn,
}

/// Declick guard, not a DJ-tunable value.
const RESET_RAMP_SECONDS: f64 = 0.005;

impl<S: Samples> OutputStage<S> {
    pub fn scratch_len(channels: usize) -> usize {
        SCRATCH_FRAMES * channels.max(1)
    }

    pub fn new(sample_rate: u32, channels: usize, mut dry: S) -> Result<Self, SetupError> {
        let dry_len = Self::scratch_len(channels);
        if dry.as_mut().len() < dry_len {
            return Err(SetupError::MemoryTooSmall);
        }
        // `Math.Round` rounds halves to even.
        let ramp_frames = (libm::rint(RESET_RAMP_SECONDS * f64::from(sample_rate)) as usize).max(1);
        Ok(Self {
            dry,
            dry_len,
            ramp_frames,
            reset_pending: false,
            fade_stage: FadeStage::Normal,
            fade: 1.0,
            mix_target: 1.0,
            mix: 1.0,
            mix_skipping: false,
        })
    }

    /// Held to 0..1; not-a-number is ignored.
    pub fn set_mix(&mut self, value: f64) {
        if value.is_nan() {
            return;
        }
        self.mix_target = value.clamp(0.0, 1.0) as f32;
    }

    /// Fade out, reset the effect's state, fade back in.
    ///
    /// The fade scales the whole output, dry signal included: the deck is silent for the rest of the buffer in which
    /// the fade reaches zero, then fades in.
    pub fn request_reset(&mut self) {
        self.reset_pending = true;
    }

    /// Blends `dry + (wet - dry) * mix`, ramping the mix per frame. At a settled mix of 1 the effect's own output is
    /// left as it is, bit for bit.
    fn process_mixed(&mut self, buf: &mut [f32], channels: usize, dsp: &mut dyn Effect) {
        let target = self.mix_target;
        if self.mix == 1.0 && target == 1.0 {
            self.mix_skipping = false;
            dsp.process(buf, channels);
            return;
        }
        if self.mix == 0.0 && target == 0.0 && dsp.skip_at_mix_zero() {
            if !self.mix_skipping {
                dsp.reset_state();
                self.mix_skipping = true;
            }
            return;
        }
        self.mix_skipping = false;

        let step = 1.0 / self.ramp_frames as f32;
        let chunk_frames = (self.dry_len / channels).max(1);
        let frames = buf.len() / channels;
        let Some(whole) = buf.get_mut(..frames * channels) else {
            return;
        };
        for chunk in whole.chunks_mut(chunk_frames * channels) {
            // Only too short when there are more channels than the scratch holds, which the C# cannot do either.
            let Some(dry) = self.dry.as_mut().get_mut(..chunk.len()) else {
                return;
            };
            dry.copy_from_slice(chunk);
            dsp.process(chunk, channels);
            for (wet_frame, dry_frame) in chunk
                .chunks_exact_mut(channels)
                .zip(dry.chunks_exact(channels))
            {
                if self.mix < target {
                    self.mix = minf(target, self.mix + step);
                } else if self.mix > target {
                    self.mix = maxf(target, self.mix - step);
                }
                for (wet, &dry) in wet_frame.iter_mut().zip(dry_frame) {
                    *wet = dry + (*wet - dry) * self.mix;
                }
            }
        }
    }

    pub fn process(&mut self, buf: &mut [f32], channels: usize, dsp: &mut dyn Effect) {
        if channels == 0 {
            return;
        }
        if self.fade_stage == FadeStage::Normal && !self.reset_pending {
            self.process_mixed(buf, channels, dsp);
            return;
        }

        // A request taken while fading out is absorbed: the reset has not run yet and will run at the end of this
        // fade. While fading in it starts a new fade-out from the current level, without a jump.
        if core::mem::take(&mut self.reset_pending) && self.fade_stage != FadeStage::FadingOut {
            self.fade_stage = FadeStage::FadingOut;
        }

        self.process_mixed(buf, channels, dsp);

        let step = 1.0 / self.ramp_frames as f32;
        let frames = buf.len() / channels;
        for i in 0..frames {
            let base = i * channels;
            let Some(frame) = buf.get_mut(base..base + channels) else {
                return;
            };
            match self.fade_stage {
                FadeStage::FadingOut => {
                    self.fade = maxf(0.0, self.fade - step);
                    for sample in frame {
                        *sample *= self.fade;
                    }
                    if self.fade == 0.0 {
                        dsp.reset_state();
                        if let Some(rest) = buf.get_mut(base + channels..) {
                            rest.fill(0.0);
                        }
                        self.fade_stage = FadeStage::FadingIn;
                        return;
                    }
                }
                FadeStage::FadingIn => {
                    self.fade = minf(1.0, self.fade + step);
                    for sample in frame {
                        *sample *= self.fade;
                    }
                    if self.fade == 1.0 {
                        self.fade_stage = FadeStage::Normal;
                        return;
                    }
                }
                FadeStage::Normal => return,
            }
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    /// Turns every sample into 1, and counts its resets.
    struct Ones {
        resets: usize,
        calls: usize,
        skip: bool,
    }

    impl Effect for Ones {
        fn process(&mut self, buf: &mut [f32], _channels: usize) {
            self.calls += 1;
            buf.fill(1.0);
        }

        fn reset_state(&mut self) {
            self.resets += 1;
        }

        fn skip_at_mix_zero(&self) -> bool {
            self.skip
        }
    }

    fn ones(skip: bool) -> Ones {
        Ones {
            resets: 0,
            calls: 0,
            skip,
        }
    }

    #[test]
    fn short_memory_is_refused() {
        let mut dry = [0.0; 2 * SCRATCH_FRAMES - 1];
        let built = OutputStage::new(48_000, 2, &mut dry[..]);
        assert_eq!(built.err(), Some(SetupError::MemoryTooSmall));
    }

    #[test]
    fn the_ramp_is_five_milliseconds_and_a_reset_silences_the_rest_of_the_buffer() {
        let mut dry = [0.0; 2 * SCRATCH_FRAMES];
        let mut stage = OutputStage::new(48_000, 2, &mut dry[..]).unwrap();
        let mut dsp = ones(false);
        stage.request_reset();
        // One sample past the last whole frame: it is cleared with the rest.
        let mut buf = [0.5; 2 * 300 + 1];
        stage.process(&mut buf, 2, &mut dsp);
        assert_eq!(dsp.resets, 1);
        assert!(buf[0] < 1.0 && buf[0] > 0.99);
        assert!(buf[2 * 241..].iter().all(|&s| s == 0.0));
    }

    #[test]
    fn a_settled_mix_of_zero_resets_a_skipping_effect_once() {
        let mut dry = [0.0; 2 * SCRATCH_FRAMES];
        let mut stage = OutputStage::new(48_000, 2, &mut dry[..]).unwrap();
        let mut dsp = ones(true);
        stage.set_mix(-3.0);
        stage.set_mix(f64::NAN);
        let mut buf = [0.0; 2 * 600];
        stage.process(&mut buf, 2, &mut dsp);
        // Three chunks of 256 frames or less while the mix ramps down.
        assert_eq!((dsp.calls, dsp.resets), (3, 0));
        for _ in 0..3 {
            let mut buf = [0.25; 64];
            stage.process(&mut buf, 2, &mut dsp);
            assert!(buf.iter().all(|&s| s == 0.25));
        }
        assert_eq!((dsp.calls, dsp.resets), (3, 1));
    }

    #[test]
    fn no_channels_does_nothing() {
        let mut dry = [0.0; SCRATCH_FRAMES];
        let mut stage = OutputStage::new(48_000, 0, &mut dry[..]).unwrap();
        let mut dsp = ones(false);
        let mut buf = [0.5; 8];
        stage.process(&mut buf, 0, &mut dsp);
        assert_eq!(dsp.calls, 0);
    }
}
