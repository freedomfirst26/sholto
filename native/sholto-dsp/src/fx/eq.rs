//! `Mixing/BiquadEq3Band.cs`.

use crate::maths::{cos, sin};
use crate::{Effect, Samples, SetupError};

use super::smooth::{flush_denormals, smooth_toward};
use super::{EffectParam, MIX_PARAM, MIX_PARAM_ID, ParamCurve};

pub const ID: &str = "eq3";
/// `WaveformBandFrequencies`.
pub const LOW_MID_HZ: f32 = 250.0;
pub const MID_HIGH_HZ: f32 = 4000.0;
/// Two second-order sections for each of low, high, and the two halves of mid.
pub const BIQUADS: usize = 8;

const fn band(id: u32, name: &'static str) -> EffectParam {
    EffectParam {
        id,
        name,
        min: 0.0,
        max: 2.0,
        default: 1.0,
        curve: ParamCurve::Linear,
    }
}

pub const PARAMS: &[EffectParam] = &[band(0, "Low"), band(1, "Mid"), band(2, "High"), MIX_PARAM];

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct EqSettings {
    /// Linear gains for low, mid and high.
    pub gains: [f32; 3],
}

#[derive(Clone, Debug)]
pub struct EqControl {
    settings: EqSettings,
}

impl Default for EqControl {
    fn default() -> Self {
        Self {
            settings: EqSettings { gains: [1.0; 3] },
        }
    }
}

impl EqControl {
    pub fn settings(&self) -> EqSettings {
        self.settings
    }

    pub fn apply(&mut self, param: u32, value: f64) -> Option<EqSettings> {
        // As the C#: any id but 0 and 1 is the high band, and the gain is neither clamped nor checked.
        let band = match param {
            MIX_PARAM_ID => return None,
            0 => 0,
            1 => 1,
            _ => 2,
        };
        if let Some(gain) = self.settings.gains.get_mut(band) {
            *gain = value as f32;
        }
        Some(self.settings)
    }
}

/// Coefficients of one second-order section: RBJ Audio EQ Cookbook, run in direct form II transposed.
#[derive(Clone, Copy, Debug)]
struct Biquad {
    b0: f32,
    b1: f32,
    b2: f32,
    a1: f32,
    a2: f32,
}

#[derive(Clone, Copy)]
enum Pass {
    Low,
    High,
}

impl Biquad {
    fn design(pass: Pass, fc: f32, q: f32, sample_rate: u32) -> Self {
        let w0 = 2.0 * core::f64::consts::PI * f64::from(fc) / f64::from(sample_rate);
        let cos_w = cos(w0);
        let alpha = sin(w0) / (2.0 * f64::from(q));
        let (b0, b1, b2) = match pass {
            Pass::Low => ((1.0 - cos_w) / 2.0, 1.0 - cos_w, (1.0 - cos_w) / 2.0),
            Pass::High => ((1.0 + cos_w) / 2.0, -(1.0 + cos_w), (1.0 + cos_w) / 2.0),
        };
        let a0 = 1.0 + alpha;
        let a1 = -2.0 * cos_w;
        let a2 = 1.0 - alpha;
        Self {
            b0: (b0 / a0) as f32,
            b1: (b1 / a0) as f32,
            b2: (b2 / a0) as f32,
            a1: (a1 / a0) as f32,
            a2: (a2 / a0) as f32,
        }
    }

    /// `z` is this section's `[z1, z2]` for one channel.
    fn step(&self, x: f32, z: &mut [f32; 2]) -> f32 {
        let [z1, z2] = z;
        let y = self.b0 * x + *z1;
        *z1 = self.b1 * x - self.a1 * y + *z2;
        *z2 = self.b2 * x - self.a2 * y;
        y
    }
}

/// Q of each Butterworth section; two cascaded make a Linkwitz-Riley fourth-order crossover.
///
/// The digits are the C#'s: as an f32 they are one step above `FRAC_1_SQRT_2`, which is audible to nobody and changes
/// the last bit of two samples in three.
#[allow(clippy::approx_constant)]
const BUTTERWORTH_Q: f32 = 0.7071068;

/// One-pole gain smoothing coefficient: about 5 ms to 63 % of a step.
const GAIN_SMOOTH_ALPHA: f32 = 0.00045;

pub struct Eq<S> {
    channels: usize,
    settings: EqSettings,
    /// z1 and z2 per biquad per channel: all of one channel's sections together.
    state: S,
    low_pass: Biquad,
    mid_high_pass: Biquad,
    mid_low_pass: Biquad,
    high_pass: Biquad,
    gains: [f32; 3],
    /// True while the unity fast path is passing the input through untouched.
    bypassed: bool,
}

fn at_unity(targets: [f32; 3], gains: [f32; 3]) -> bool {
    targets == [1.0; 3] && gains == [1.0; 3]
}

impl<S: Samples> Eq<S> {
    pub fn state_len(channels: usize) -> usize {
        BIQUADS * 2 * channels.max(1)
    }

    pub fn new(
        sample_rate: u32,
        channels: usize,
        settings: EqSettings,
        mut state: S,
    ) -> Result<Self, SetupError> {
        let channels = channels.max(1);
        let Some(used) = state.as_mut().get_mut(..Self::state_len(channels)) else {
            return Err(SetupError::MemoryTooSmall);
        };
        used.fill(0.0);
        let design = |pass, fc| Biquad::design(pass, fc, BUTTERWORTH_Q, sample_rate);
        Ok(Self {
            channels,
            settings,
            state,
            low_pass: design(Pass::Low, LOW_MID_HZ),
            mid_high_pass: design(Pass::High, LOW_MID_HZ),
            mid_low_pass: design(Pass::Low, MID_HIGH_HZ),
            high_pass: design(Pass::High, MID_HIGH_HZ),
            gains: [1.0; 3],
            bypassed: true,
        })
    }

    pub fn set(&mut self, settings: EqSettings) {
        self.settings = settings;
    }

    /// The filter state of every channel built for.
    fn used_state(&mut self) -> &mut [f32] {
        let len = Self::state_len(self.channels);
        self.state.as_mut().get_mut(..len).unwrap_or_default()
    }
}

impl<S: Samples> Effect for Eq<S> {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        if channels == 0 || channels > self.channels {
            return;
        }
        let [t0, t1, t2] = self.settings.gains;

        // Fast path: every band settled at unity passes the input through untouched.
        let unity = at_unity(self.settings.gains, self.gains);
        if unity && self.bypassed {
            return;
        }
        // Just settled at unity: this buffer crossfades from the filtered sum to the dry input.
        let entering_bypass = unity;
        self.bypassed = false;

        let [mut g0, mut g1, mut g2] = self.gains;
        let frames = buf.len() / channels;
        let fade_step = if frames > 0 { 1.0 / frames as f32 } else { 1.0 };
        let (low_pass, high_pass) = (self.low_pass, self.high_pass);
        let (mid_high_pass, mid_low_pass) = (self.mid_high_pass, self.mid_low_pass);
        let (pairs, _) = self.state.as_mut().as_chunks_mut::<2>();
        let (sections, _) = pairs.as_chunks_mut::<BIQUADS>();

        for (i, frame) in buf.chunks_exact_mut(channels).enumerate() {
            g0 = smooth_toward(g0, t0, GAIN_SMOOTH_ALPHA);
            g1 = smooth_toward(g1, t1, GAIN_SMOOTH_ALPHA);
            g2 = smooth_toward(g2, t2, GAIN_SMOOTH_ALPHA);
            let to_dry = if entering_bypass {
                (i + 1) as f32 * fade_step
            } else {
                0.0
            };

            for (sample, z) in frame.iter_mut().zip(sections.iter_mut()) {
                let [lp_a, lp_b, mhp_a, mhp_b, mlp_a, mlp_b, hp_a, hp_b] = z;
                let x = *sample;

                let lo = low_pass.step(low_pass.step(x, lp_a), lp_b);
                let mid = mid_high_pass.step(mid_high_pass.step(x, mhp_a), mhp_b);
                let mid = mid_low_pass.step(mid_low_pass.step(mid, mlp_a), mlp_b);
                let hi = high_pass.step(high_pass.step(x, hp_a), hp_b);

                let wet = lo * g0 + mid * g1 + hi * g2;
                *sample = wet + (x - wet) * to_dry;
            }
        }

        self.gains = [g0, g1, g2];
        if entering_bypass {
            self.bypassed = true;
            self.used_state().fill(0.0);
        } else {
            flush_denormals(self.used_state());
        }
    }

    fn reset_state(&mut self) {
        self.gains = self.settings.gains;
        self.bypassed = at_unity(self.gains, self.gains);
        self.used_state().fill(0.0);
    }

    fn skip_at_mix_zero(&self) -> bool {
        true
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    const FRAMES: usize = 512;

    fn unity() -> EqSettings {
        EqSettings { gains: [1.0; 3] }
    }

    fn signal() -> [f32; 2 * FRAMES] {
        core::array::from_fn(|i| if i % 7 < 3 { 0.5 } else { -0.25 })
    }

    #[test]
    fn short_memory_is_refused() {
        let mut state = [0.0; 2 * BIQUADS * 2 - 1];
        let built = Eq::new(48_000, 2, unity(), &mut state[..]);
        assert_eq!(built.err(), Some(SetupError::MemoryTooSmall));
    }

    #[test]
    fn a_gain_is_neither_clamped_nor_checked() {
        let mut control = EqControl::default();
        assert_eq!(control.apply(0, -3.0).unwrap().gains, [-3.0, 1.0, 1.0]);
        assert_eq!(control.apply(1, 9.0).unwrap().gains, [-3.0, 9.0, 1.0]);
        assert!(control.apply(2, f64::NAN).unwrap().gains[2].is_nan());
        assert_eq!(control.apply(42, 0.5).unwrap().gains[2], 0.5);
        assert_eq!(control.apply(MIX_PARAM_ID, 0.5), None);
    }

    #[test]
    fn going_back_to_unity_enters_the_bypass_again() {
        let mut state = [0.0; 2 * BIQUADS * 2];
        let mut eq = Eq::new(48_000, 2, unity(), &mut state[..]).unwrap();
        let mut buf = signal();
        eq.process(&mut buf, 2);
        assert_eq!(buf, signal());

        eq.set(EqSettings {
            gains: [0.0, 1.0, 1.0],
        });
        eq.process(&mut buf, 2);
        assert_ne!(buf, signal());

        eq.set(unity());
        for _ in 0..100 {
            let mut buf = signal();
            eq.process(&mut buf, 2);
        }
        assert!(eq.bypassed);
        assert!(eq.used_state().iter().all(|&z| z == 0.0));
        let mut buf = signal();
        eq.process(&mut buf, 2);
        assert_eq!(buf, signal());
    }

    #[test]
    fn a_reset_snaps_the_gains_onto_their_targets() {
        let mut state = [0.0; 2 * BIQUADS * 2];
        let mut eq = Eq::new(48_000, 2, unity(), &mut state[..]).unwrap();
        eq.set(EqSettings {
            gains: [0.0, 0.5, 2.0],
        });
        eq.reset_state();
        assert_eq!(eq.gains, [0.0, 0.5, 2.0]);
        assert!(!eq.bypassed);
        eq.set(unity());
        eq.reset_state();
        assert!(eq.bypassed);
    }

    #[test]
    fn more_channels_than_built_for_are_left_alone() {
        let mut state = [0.0; BIQUADS * 2];
        let settings = EqSettings { gains: [0.0; 3] };
        let mut eq = Eq::new(48_000, 1, settings, &mut state[..]).unwrap();
        let mut buf = signal();
        eq.process(&mut buf, 2);
        eq.process(&mut buf, 0);
        assert_eq!(buf, signal());
    }
}
