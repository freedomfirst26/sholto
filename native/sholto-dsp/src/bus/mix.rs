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
///
/// The master bus gets the deck's `master_gain` (channel and crossfader). The headphones get the cued deck at full level,
/// before the fader, times the knob's cue side, plus the deck's share of the master times the knob's master side. Until
/// the knob is turned the cue side is 1 and the master side is 1 only with MASTER CUE on.
pub fn bus_gains(
    cue_active: bool,
    master_gain: f32,
    master_cue: bool,
    knob: Option<HeadphoneMix>,
) -> BusGains {
    let (cue_side, master_side) = match knob {
        Some(mix) => (mix.cue, mix.master),
        None => (1.0, if master_cue { 1.0 } else { 0.0 }),
    };
    let cue: f32 = if cue_active { 1.0 } else { 0.0 };
    BusGains {
        master: master_gain,
        cue: cue * cue_side + master_gain * master_side,
    }
}

/// `MixDeckInto`: adds `frames` of a deck's stereo to the device buffer of 2, 4 or any other number of channels.
///
/// The first two channels are the master; with four or more, the next two are the headphones; the rest are untouched.
pub fn mix_deck_into(
    buf: &mut [f32],
    stereo: &[f32],
    frames: usize,
    channels: usize,
    gains: BusGains,
) {
    for f in 0..frames {
        let Some(&[l, r]) = stereo.get(f * 2..).and_then(|tail| tail.first_chunk::<2>()) else {
            break;
        };
        let Some(out) = buf.get_mut(f * channels..) else {
            break;
        };
        if channels >= 4 {
            let Some([master_l, master_r, cue_l, cue_r]) = out.first_chunk_mut::<4>() else {
                break;
            };
            *master_l += l * gains.master;
            *master_r += r * gains.master;
            *cue_l += l * gains.cue;
            *cue_r += r * gains.cue;
        } else {
            let Some([master_l, master_r]) = out.first_chunk_mut::<2>() else {
                break;
            };
            *master_l += l * gains.master;
            *master_r += r * gains.master;
        }
    }
}
