//! `CueOutputRouter`: what each deck gives each bus. The loop over the decks, the meter, the limiters and the tap are
//! the engine's.

/// `HeadphoneMixGains`.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct HeadphoneMix {
    pub cue: f32,
    pub master: f32,
}

impl HeadphoneMix {
    pub fn new(cue: f32, master: f32) -> Self {
        Self {
            cue: cue.clamp(0.0, 1.0),
            master: master.clamp(0.0, 1.0),
        }
    }
}

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct BusGains {
    pub master: f32,
    pub cue: f32,
}

/// One deck's gains before headroom. `knob` is `None` until the headphone MIX knob is first turned.
pub fn bus_gains(
    cue_active: bool,
    master_gain: f32,
    master_cue: bool,
    knob: Option<HeadphoneMix>,
) -> BusGains {
    // To port.
    let _ = (cue_active, master_gain, master_cue, knob);
    BusGains {
        master: 0.0,
        cue: 0.0,
    }
}

/// `MixDeckInto`: adds `frames` of a deck's stereo to the device buffer of 2, 4 or any other number of channels.
pub fn mix_deck_into(
    buf: &mut [f32],
    stereo: &[f32],
    frames: usize,
    channels: usize,
    gains: BusGains,
) {
    // To port.
    let _ = (buf, stereo, frames, channels, gains);
}
