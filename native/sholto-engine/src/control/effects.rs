//! One deck's control halves.

use sholto_dsp::fx::color_filter::ColorFilterControl;
use sholto_dsp::fx::crush::CrushControl;
use sholto_dsp::fx::echo::{self, EchoControl};
use sholto_dsp::fx::eq::EqControl;
use sholto_dsp::fx::flanger::FlangerControl;
use sholto_dsp::fx::reverb::{ReverbControl, ReverbParams};
use sholto_dsp::fx::roll::RollControl;
use sholto_dsp::fx::sweep::SweepControl;
use sholto_dsp::fx::trans::TransControl;
use sholto_dsp::fx::trim::TrimControl;
use sholto_dsp::fx::{DEFAULT_BPM, EffectKind, EffectSettings};

use crate::abi::sh_engine_config;

/// The channels of a deck's chain (`SoundFlowDeckFormat`).
pub const DECK_CHANNELS: usize = 2;

/// No music is near this. A faster tempo would send the sweeps' phases to infinity, where the C# throws.
const MAX_BPM: f64 = 100_000.0;

pub struct EffectControls {
    pub trim: TrimControl,
    pub eq: EqControl,
    pub echo: EchoControl,
    pub roll: RollControl,
    pub crush: CrushControl,
    pub trans: TransControl,
    pub reverb: ReverbControl,
    pub flanger: FlangerControl,
    pub sweep: SweepControl,
    pub color: ColorFilterControl,
    /// The deck's latest tempo.
    bpm: f64,
}

impl EffectControls {
    pub fn new(config: &sh_engine_config) -> Self {
        let rate = config.sample_rate;
        Self {
            trim: TrimControl::new(config.options.trim_max_db),
            eq: EqControl::default(),
            echo: EchoControl::new(rate),
            roll: RollControl::new(rate),
            crush: CrushControl::default(),
            trans: TransControl::default(),
            reverb: ReverbControl::new(rate, DECK_CHANNELS, reverb_params(config)),
            flanger: FlangerControl::new(rate),
            sweep: SweepControl::new(rate),
            color: ColorFilterControl::new(rate),
            bpm: DEFAULT_BPM,
        }
    }

    /// One effect's own parameter (not the mix). `None` when nothing changes.
    pub fn param(&mut self, effect: EffectKind, param: u32, value: f64) -> Option<EffectSettings> {
        use EffectSettings as S;
        match effect {
            EffectKind::Trim => self.trim.apply(param, value).map(S::Trim),
            EffectKind::Eq => self.eq.apply(param, value).map(S::Eq),
            EffectKind::Echo => {
                // `DeckMixer.SetEcho`: the echo takes the deck's tempo as it is switched on.
                if param == echo::ENABLED_PARAM && value != 0.0 {
                    self.echo.set_tempo(self.bpm);
                }
                self.echo.apply(param, value).map(S::Echo)
            }
            EffectKind::Roll => self.roll.apply(param, value).map(S::Roll),
            EffectKind::Crush => self.crush.apply(param, value).map(S::Crush),
            EffectKind::Trans => self.trans.apply(param, value).map(S::Trans),
            EffectKind::Reverb => self.reverb.apply(param, value).map(S::Reverb),
            EffectKind::Flanger => self.flanger.apply(param, value).map(S::Flanger),
            EffectKind::FilterSweep => self.sweep.apply(param, value).map(S::FilterSweep),
            EffectKind::ColorFilter => self.color.apply(param, value).map(S::ColorFilter),
        }
    }

    /// The new tempo for every tempo-synced effect. The echo takes it only while it is on: an echo that is off may be
    /// ringing out, and its read position must not move (`DeckMixer.PushTempo`).
    pub fn tempo(&mut self, bpm: f64) -> [Option<EffectSettings>; 5] {
        // A tempo that cannot be one is taken as an unknown tempo, which each effect reads as the default.
        let bpm = if bpm <= MAX_BPM { bpm } else { 0.0 };
        self.bpm = bpm;
        let echo = self
            .echo
            .settings()
            .on
            .then(|| EffectSettings::Echo(self.echo.set_tempo(bpm)));
        [
            echo,
            Some(EffectSettings::Roll(self.roll.set_tempo(bpm))),
            Some(EffectSettings::Reverb(self.reverb.set_tempo(bpm))),
            Some(EffectSettings::Flanger(self.flanger.set_tempo(bpm))),
            Some(EffectSettings::FilterSweep(self.sweep.set_tempo(bpm))),
        ]
    }

    pub fn grid(&mut self, anchor_sec: Option<f64>, beat_period_sec: f64) -> EffectSettings {
        EffectSettings::Trans(self.trans.set_grid(anchor_sec, beat_period_sec))
    }

    /// The control half of a reset; `None` for an effect with no switch.
    pub fn reset(&mut self, effect: EffectKind) -> Option<EffectSettings> {
        use EffectSettings as S;
        match effect {
            EffectKind::Echo => Some(S::Echo(self.echo.reset())),
            EffectKind::Roll => Some(S::Roll(self.roll.reset())),
            EffectKind::Crush => Some(S::Crush(self.crush.reset())),
            EffectKind::Trans => Some(S::Trans(self.trans.reset())),
            EffectKind::Reverb => Some(S::Reverb(self.reverb.reset())),
            EffectKind::Flanger => Some(S::Flanger(self.flanger.reset())),
            EffectKind::FilterSweep => Some(S::FilterSweep(self.sweep.reset())),
            EffectKind::Trim | EffectKind::Eq | EffectKind::ColorFilter => None,
        }
    }
}

pub fn reverb_params(config: &sh_engine_config) -> ReverbParams {
    let o = &config.options;
    ReverbParams {
        min_seconds: o.reverb_min_seconds,
        max_seconds: o.reverb_max_seconds,
        damping: o.reverb_damping,
        wet_gain: o.reverb_wet_gain,
        input_gain: o.reverb_input_gain,
    }
}
