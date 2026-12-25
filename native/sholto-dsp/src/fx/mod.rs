//! The deck effects. Each is in two halves. A `*Control` holds what knobs and tempo mean: it turns an order into a
//! plain `Copy` settings value, and may use the maths library. The effect itself takes that value with `set` and
//! processes buffers. Both halves may run on any thread; neither allocates.
pub mod color_filter;
pub mod crush;
pub mod echo;
pub mod eq;
pub mod flanger;
pub mod reverb;
pub mod roll;
pub mod smooth;
pub mod stage;
pub mod sweep;
pub mod tempo;
pub mod trans;
pub mod trim;

/// The wet/dry parameter every effect has; it belongs to the output stage.
pub const MIX_PARAM_ID: u32 = 100;

/// `DeckMixer.DefaultBpm`.
pub const DEFAULT_BPM: f64 = 128.0;

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum ParamCurve {
    Linear,
    Logarithmic,
    Boolean,
}

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct EffectParam {
    pub id: u32,
    pub name: &'static str,
    pub min: f64,
    pub max: f64,
    pub default: f64,
    pub curve: ParamCurve,
}

/// The last entry of every effect's parameter table.
pub const MIX_PARAM: EffectParam = EffectParam {
    id: MIX_PARAM_ID,
    name: "Mix",
    min: 0.0,
    max: 1.0,
    default: 1.0,
    curve: ParamCurve::Linear,
};

/// The deck chain in processing order. The number is the effect's id across the boundary.
#[repr(u32)]
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum EffectKind {
    Trim = 0,
    Eq = 1,
    Echo = 2,
    Roll = 3,
    Crush = 4,
    Trans = 5,
    Reverb = 6,
    Flanger = 7,
    FilterSweep = 8,
    ColorFilter = 9,
}

impl EffectKind {
    pub const CHAIN: [EffectKind; 10] = [
        Self::Trim,
        Self::Eq,
        Self::Echo,
        Self::Roll,
        Self::Crush,
        Self::Trans,
        Self::Reverb,
        Self::Flanger,
        Self::FilterSweep,
        Self::ColorFilter,
    ];

    pub fn id(self) -> &'static str {
        match self {
            Self::Trim => trim::ID,
            Self::Eq => eq::ID,
            Self::Echo => echo::ID,
            Self::Roll => roll::ID,
            Self::Crush => crush::ID,
            Self::Trans => trans::ID,
            Self::Reverb => reverb::ID,
            Self::Flanger => flanger::ID,
            Self::FilterSweep => sweep::ID,
            Self::ColorFilter => color_filter::ID,
        }
    }

    pub fn params(self) -> &'static [EffectParam] {
        match self {
            Self::Trim => trim::PARAMS,
            Self::Eq => eq::PARAMS,
            Self::Echo => echo::PARAMS,
            Self::Roll => roll::PARAMS,
            Self::Crush => crush::PARAMS,
            Self::Trans => trans::PARAMS,
            Self::Reverb => reverb::PARAMS,
            Self::Flanger => flanger::PARAMS,
            Self::FilterSweep => sweep::PARAMS,
            Self::ColorFilter => color_filter::PARAMS,
        }
    }
}

/// Any effect's settings, for an order that carries them to the sound thread.
#[derive(Clone, Copy, Debug, PartialEq)]
pub enum EffectSettings {
    Trim(trim::TrimSettings),
    Eq(eq::EqSettings),
    Echo(echo::EchoSettings),
    Roll(roll::RollSettings),
    Crush(crush::CrushSettings),
    Trans(trans::TransSettings),
    Reverb(reverb::ReverbSettings),
    Flanger(flanger::FlangerSettings),
    FilterSweep(sweep::SweepSettings),
    ColorFilter(color_filter::FilterCoeffs),
}
