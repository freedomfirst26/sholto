//! The effects in deck order (`DeckEffectFactory.DeckChain`): trim, EQ, echo, roll, crush, trans, reverb, flanger,
//! filter sweep, colour filter, each inside its output stage.

use sholto_dsp::fx::color_filter::ColorFilter;
use sholto_dsp::fx::crush::Crush;
use sholto_dsp::fx::echo::Echo;
use sholto_dsp::fx::eq::Eq;
use sholto_dsp::fx::flanger::{Flanger, FlangerParams};
use sholto_dsp::fx::reverb::Reverb;
use sholto_dsp::fx::roll::Roll;
use sholto_dsp::fx::stage::OutputStage;
use sholto_dsp::fx::sweep::{Sweep, SweepParams};
use sholto_dsp::fx::trans::{Trans, TransClock};
use sholto_dsp::fx::trim::Trim;
use sholto_dsp::fx::{EffectKind, EffectSettings};
use sholto_dsp::{Effect, SetupError};

use crate::abi::sh_engine_config;
use crate::control::EffectControls;
use crate::control::effects::{DECK_CHANNELS, reverb_params};

/// Memory the engine owns.
pub type Mem = Box<[f32]>;

pub fn memory(len: usize) -> Mem {
    vec![0.0; len].into_boxed_slice()
}

pub struct Chain {
    /// One per effect, in [`EffectKind::CHAIN`] order.
    stages: Box<[OutputStage<Mem>]>,
    trim: Trim,
    eq: Eq<Mem>,
    echo: Echo<Mem>,
    roll: Roll<Mem>,
    crush: Crush<Mem>,
    trans: Trans,
    reverb: Reverb<Mem>,
    flanger: Flanger<Mem>,
    sweep: Sweep<Mem>,
    color: ColorFilter<Mem>,
}

impl Chain {
    /// Allocates all of the chain's memory. Not for the sound thread.
    pub fn new(config: &sh_engine_config) -> Result<Self, SetupError> {
        let rate = config.sample_rate;
        let o = &config.options;
        let channels = DECK_CHANNELS;
        // The settings each control half starts with.
        let controls = EffectControls::new(config);
        let drive = o.drive_reference as f32;
        let flanger = FlangerParams {
            min_delay_ms: o.flanger_min_delay_ms,
            max_delay_ms: o.flanger_max_delay_ms,
            feedback: o.flanger_feedback,
        };
        let sweep = SweepParams {
            resonance: o.filter_resonance,
            min_hz: o.filter_min_hz,
            max_hz: o.filter_max_hz,
        };
        let stages = EffectKind::CHAIN
            .iter()
            .map(|_| {
                let len = OutputStage::<Mem>::scratch_len(channels);
                OutputStage::new(rate, channels, memory(len))
            })
            .collect::<Result<Vec<_>, _>>()?
            .into_boxed_slice();
        Ok(Self {
            stages,
            trim: Trim::new(rate, controls.trim.settings()),
            eq: Eq::new(
                rate,
                channels,
                controls.eq.settings(),
                memory(Eq::<Mem>::state_len(channels)),
            )?,
            echo: Echo::new(
                rate,
                channels,
                controls.echo.settings(),
                memory(Echo::<Mem>::memory_len(rate, channels)),
            )?,
            roll: Roll::new(
                rate,
                channels,
                controls.roll.settings(),
                memory(Roll::<Mem>::memory_len(rate, channels)),
            )?,
            crush: Crush::new(
                rate,
                channels,
                drive,
                controls.crush.settings(),
                memory(Crush::<Mem>::held_len(channels)),
            )?,
            trans: Trans::new(rate, controls.trans.settings()),
            reverb: Reverb::new(
                rate,
                channels,
                reverb_params(config),
                controls.reverb.settings(),
                memory(Reverb::<Mem>::memory_len(rate, channels)),
            )?,
            flanger: Flanger::new(
                rate,
                channels,
                flanger,
                controls.flanger.settings(),
                memory(Flanger::<Mem>::memory_len(rate, channels, &flanger)),
            )?,
            sweep: Sweep::new(
                rate,
                channels,
                sweep,
                controls.sweep.settings(),
                memory(Sweep::<Mem>::memory_len(channels)),
            )?,
            color: ColorFilter::new(
                channels,
                drive,
                controls.color.settings(),
                memory(ColorFilter::<Mem>::state_len(channels)),
            )?,
        })
    }

    pub fn set(&mut self, settings: EffectSettings) {
        match settings {
            EffectSettings::Trim(s) => self.trim.set(s),
            EffectSettings::Eq(s) => self.eq.set(s),
            EffectSettings::Echo(s) => self.echo.set(s),
            EffectSettings::Roll(s) => self.roll.set(s),
            EffectSettings::Crush(s) => self.crush.set(s),
            EffectSettings::Trans(s) => self.trans.set(s),
            EffectSettings::Reverb(s) => self.reverb.set(s),
            EffectSettings::Flanger(s) => self.flanger.set(s),
            EffectSettings::FilterSweep(s) => self.sweep.set(s),
            EffectSettings::ColorFilter(s) => self.color.set(s),
        }
    }

    pub fn set_mix(&mut self, effect: EffectKind, mix: f64) {
        if let Some(stage) = self.stages.get_mut(effect as usize) {
            stage.set_mix(mix);
        }
    }

    pub fn request_reset(&mut self, effect: EffectKind) {
        if let Some(stage) = self.stages.get_mut(effect as usize) {
            stage.request_reset();
        }
    }

    /// Runs the whole chain over one buffer of the deck's stereo, silent or not. `clock` is where the deck is after
    /// the buffer was read.
    pub fn process(&mut self, buf: &mut [f32], clock: TransClock) {
        for (kind, stage) in EffectKind::CHAIN.into_iter().zip(self.stages.iter_mut()) {
            let effect: &mut dyn Effect = match kind {
                EffectKind::Trim => &mut self.trim,
                EffectKind::Eq => &mut self.eq,
                EffectKind::Echo => &mut self.echo,
                EffectKind::Roll => &mut self.roll,
                EffectKind::Crush => &mut self.crush,
                EffectKind::Trans => {
                    self.trans.set_clock(Some(clock));
                    &mut self.trans
                }
                EffectKind::Reverb => &mut self.reverb,
                EffectKind::Flanger => &mut self.flanger,
                EffectKind::FilterSweep => &mut self.sweep,
                EffectKind::ColorFilter => &mut self.color,
            };
            stage.process(buf, DECK_CHANNELS, effect);
        }
    }
}
