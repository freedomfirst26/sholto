//! `Mixing/DjFilter.cs`.

use crate::maths::{expf, logf, tanf, tanhf};
use crate::{Effect, Samples, SetupError};

use super::smooth::flush_denormals;
use super::{EffectParam, MIX_PARAM, MIX_PARAM_ID, ParamCurve};

// The sweep: the cutoffs at the edges of the dead zone are far outside the audible band.
const LP_MIN_HZ: f32 = 80.0;
const LP_MAX_HZ: f32 = 18_000.0;
const HP_MIN_HZ: f32 = 20.0;
const HP_MAX_HZ: f32 = 10_000.0;
const DEAD_ZONE: f32 = 0.02;
/// Resonance: about a 6 dB peak at the cutoff.
const Q: f32 = 2.0;
/// Saturation drive, before the input reference.
const DRIVE: f32 = 2.0;
/// A position closer than this to the designed one is not redesigned.
const REDESIGN_STEP: f32 = 0.001;

pub const ID: &str = "filter";

pub const PARAMS: &[EffectParam] = &[
    EffectParam {
        id: 0,
        name: "Position",
        min: 0.0,
        max: 1.0,
        default: 0.5,
        curve: ParamCurve::Linear,
    },
    MIX_PARAM,
];

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum FilterMode {
    Bypass,
    LowPass,
    HighPass,
}

/// The settings of this effect.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct FilterCoeffs {
    pub mode: FilterMode,
    pub g: f32,
    pub k: f32,
    pub a1: f32,
    pub a2: f32,
    pub a3: f32,
}

impl FilterCoeffs {
    pub const BYPASS: FilterCoeffs = FilterCoeffs {
        mode: FilterMode::Bypass,
        g: 0.0,
        k: 0.0,
        a1: 0.0,
        a2: 0.0,
        a3: 0.0,
    };
}

#[derive(Clone, Debug)]
pub struct ColorFilterControl {
    sample_rate: u32,
    designed_position: f32,
    coeffs: FilterCoeffs,
}

impl ColorFilterControl {
    pub fn new(sample_rate: u32) -> Self {
        Self {
            sample_rate,
            designed_position: -1.0,
            coeffs: FilterCoeffs::BYPASS,
        }
    }

    pub fn settings(&self) -> FilterCoeffs {
        self.coeffs
    }

    /// `None` when the position has not moved enough to redesign.
    pub fn apply(&mut self, param: u32, value: f64) -> Option<FilterCoeffs> {
        // As the C#: every id but the mix is the position.
        if param == MIX_PARAM_ID {
            return None;
        }
        // A not-a-number passes the clamp and then fails the comparison, so it is ignored.
        let position = (value as f32).clamp(0.0, 1.0);
        if libm::fabsf(position - self.designed_position) > REDESIGN_STEP {
            self.coeffs = self.design(position);
            self.designed_position = position;
            Some(self.coeffs)
        } else {
            None
        }
    }

    fn design(&self, position: f32) -> FilterCoeffs {
        if position > 0.5 - DEAD_ZONE && position < 0.5 + DEAD_ZONE {
            return FilterCoeffs::BYPASS;
        }
        let (mode, mut fc) = if position < 0.5 {
            let t = position / (0.5 - DEAD_ZONE);
            (FilterMode::LowPass, log_lerp(LP_MIN_HZ, LP_MAX_HZ, t))
        } else {
            let t = (position - (0.5 + DEAD_ZONE)) / (0.5 - DEAD_ZONE);
            (FilterMode::HighPass, log_lerp(HP_MIN_HZ, HP_MAX_HZ, t))
        };
        // Below nyquist, so the tangent stays finite.
        let sample_rate = self.sample_rate as f32;
        if fc > sample_rate * 0.45 {
            fc = sample_rate * 0.45;
        }
        let g = tanf(core::f32::consts::PI * fc / sample_rate);
        let k = 1.0 / Q;
        let a1 = 1.0 / (1.0 + g * (g + k));
        let a2 = g * a1;
        let a3 = g * a2;
        FilterCoeffs {
            mode,
            g,
            k,
            a1,
            a2,
            a3,
        }
    }
}

fn log_lerp(lo: f32, hi: f32, t: f32) -> f32 {
    expf(logf(lo) + (logf(hi) - logf(lo)) * t)
}

pub struct ColorFilter<S> {
    channels: usize,
    drive: f32,
    settings: FilterCoeffs,
    /// The two integrators per channel.
    state: S,
    /// The mode of the last buffer, to see the way into bypass.
    last_mode: FilterMode,
}

impl<S: Samples> ColorFilter<S> {
    pub fn state_len(channels: usize) -> usize {
        2 * channels.max(1)
    }

    /// `input_reference` is `EffectDriveOptions.InputReference`.
    pub fn new(
        channels: usize,
        input_reference: f32,
        settings: FilterCoeffs,
        mut state: S,
    ) -> Result<Self, SetupError> {
        let channels = channels.max(1);
        let Some(used) = state.as_mut().get_mut(..Self::state_len(channels)) else {
            return Err(SetupError::MemoryTooSmall);
        };
        used.fill(0.0);
        Ok(Self {
            channels,
            drive: DRIVE * input_reference,
            settings,
            state,
            last_mode: FilterMode::Bypass,
        })
    }

    pub fn set(&mut self, settings: FilterCoeffs) {
        self.settings = settings;
    }

    /// The integrators of every channel built for.
    fn used_state(&mut self) -> &mut [f32] {
        let len = Self::state_len(self.channels);
        self.state.as_mut().get_mut(..len).unwrap_or_default()
    }
}

impl<S: Samples> Effect for ColorFilter<S> {
    fn process(&mut self, buf: &mut [f32], channels: usize) {
        if channels == 0 || channels > self.channels {
            return;
        }
        let c = self.settings;

        // Entering bypass: clear the integrators, so leaving it again does not let out a stale tail.
        if c.mode == FilterMode::Bypass && self.last_mode != FilterMode::Bypass {
            self.used_state().fill(0.0);
        }
        self.last_mode = c.mode;
        if c.mode == FilterMode::Bypass {
            return;
        }

        let low_pass = c.mode == FilterMode::LowPass;
        let drive = self.drive;
        let inverse_drive = 1.0 / drive;
        let (state, _) = self.state.as_mut().as_chunks_mut::<2>();

        for frame in buf.chunks_exact_mut(channels) {
            for (sample, [ic1eq, ic2eq]) in frame.iter_mut().zip(state.iter_mut()) {
                let input = *sample;
                let ic1 = *ic1eq;
                let ic2 = *ic2eq;

                // TPT state-variable filter prediction.
                let v3 = input - ic2;
                let v1 = c.a1 * ic1 + c.a2 * v3;
                let v2 = ic2 + c.a2 * ic1 + c.a3 * v3;

                // Saturation inside the resonance feedback, unity gain for small signals.
                let v1 = tanhf(v1 * drive) * inverse_drive;

                *ic1eq = 2.0 * v1 - ic1;
                *ic2eq = 2.0 * v2 - ic2;

                *sample = if low_pass { v2 } else { input - c.k * v1 - v2 };
            }
        }

        // A sweep ringing out into silence must not leave the integrators subnormal.
        flush_denormals(self.used_state());
    }

    fn reset_state(&mut self) {
        self.used_state().fill(0.0);
    }

    fn skip_at_mix_zero(&self) -> bool {
        true
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn mode(control: &mut ColorFilterControl, value: f64) -> Option<FilterMode> {
        control.apply(0, value).map(|c| c.mode)
    }

    #[test]
    fn the_centre_is_bypass_and_each_side_its_own_filter() {
        let mut control = ColorFilterControl::new(48_000);
        assert_eq!(mode(&mut control, 0.5), Some(FilterMode::Bypass));
        assert_eq!(mode(&mut control, -2.0), Some(FilterMode::LowPass));
        assert_eq!(mode(&mut control, 5.0), Some(FilterMode::HighPass));
        assert_eq!(mode(&mut control, 0.479), Some(FilterMode::LowPass));
        assert_eq!(mode(&mut control, 0.481), Some(FilterMode::Bypass));
    }

    #[test]
    fn small_moves_nan_and_the_mix_are_ignored() {
        let mut control = ColorFilterControl::new(48_000);
        assert!(control.apply(0, 0.2).is_some());
        let designed = control.settings();
        assert_eq!(control.apply(0, 0.2005), None);
        assert_eq!(control.apply(0, f64::NAN), None);
        assert_eq!(control.apply(MIX_PARAM_ID, 0.9), None);
        assert_eq!(control.settings(), designed);
    }

    #[test]
    fn the_cutoff_stays_below_nyquist() {
        let mut control = ColorFilterControl::new(8_000);
        let coeffs = control.apply(0, 1.0).unwrap();
        assert_eq!(coeffs.g, tanf(core::f32::consts::PI * 3_600.0 / 8_000.0));
    }

    #[test]
    fn entering_bypass_clears_the_integrators() {
        let mut control = ColorFilterControl::new(48_000);
        let low = control.apply(0, 0.2).unwrap();
        let mut state = [0.0; 4];
        let mut filter = ColorFilter::new(2, 1.0, low, &mut state[..]).unwrap();
        let mut buf = [0.5; 64];
        filter.process(&mut buf, 2);
        assert!(filter.used_state().iter().any(|&z| z != 0.0));

        filter.set(FilterCoeffs::BYPASS);
        let mut buf = [0.5; 64];
        filter.process(&mut buf, 2);
        assert!(buf.iter().all(|&s| s == 0.5));
        assert!(filter.used_state().iter().all(|&z| z == 0.0));
    }

    #[test]
    fn short_memory_is_refused() {
        let mut state = [0.0; 3];
        let built = ColorFilter::new(2, 1.0, FilterCoeffs::BYPASS, &mut state[..]);
        assert_eq!(built.err(), Some(SetupError::MemoryTooSmall));
    }
}
