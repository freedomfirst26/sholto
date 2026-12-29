//! Bytes to a config and a list of calls. Every byte string decodes to something; when the bytes run out every further
//! read is 0.

use sholto_engine::abi::*;

use super::host::{Audio, BadBuffer, Host, Op, Rules, Stats};

/// Which calls the bytes are turned into.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum Profile {
    /// Anything: wrong deck numbers, enormous and not-a-number values, odd configs. Output is not judged by value.
    Hostile,
    /// Only values in their ranges, so the output must be finite and under the ceiling.
    Tame,
    /// Loads, stem switches, unloads, late polls and a full order ring, with hostile odds and ends.
    Buffers,
}

impl Profile {
    pub const ALL: [Profile; 3] = [Profile::Hostile, Profile::Tame, Profile::Buffers];
}

/// Limits on one run, so that no input takes long.
const MAX_OPS: usize = 300;
const MAX_RENDERED_FRAMES: u64 = 60_000;
const MAX_FLOODS: u32 = 2;
const MAX_LOANS: u64 = 1200;
const MAX_AUDIO_FRAMES: u32 = 6000;

/// What the second run of the late-read check fills released buffers with.
const OTHER_POISON: f32 = 0.625;

struct Bytes<'a>(&'a [u8]);

impl Bytes<'_> {
    fn byte(&mut self) -> u8 {
        match self.0.split_first() {
            Some((&first, rest)) => {
                self.0 = rest;
                first
            }
            None => 0,
        }
    }

    fn word(&mut self) -> u16 {
        u16::from_le_bytes([self.byte(), self.byte()])
    }

    fn long(&mut self) -> u64 {
        u64::from_le_bytes(std::array::from_fn(|_| self.byte()))
    }

    /// `0..bound`.
    fn below(&mut self, bound: u32) -> u32 {
        u32::from(self.word()) % bound.max(1)
    }

    fn flag(&mut self) -> bool {
        self.byte() & 1 == 1
    }

    fn between(&mut self, low: f64, high: f64) -> f64 {
        low + (high - low) * f64::from(self.word()) / f64::from(u16::MAX)
    }
}

struct Decoder<'a> {
    bytes: Bytes<'a>,
    hostile: bool,
    config: sh_engine_config,
    params: Vec<sh_effect_param_info>,
}

impl Decoder<'_> {
    fn value(&mut self, low: f64, high: f64) -> f64 {
        const SPECIAL: [f64; 14] = [
            f64::NAN,
            f64::INFINITY,
            f64::NEG_INFINITY,
            0.0,
            -0.0,
            1.0,
            -1.0,
            f64::MAX,
            f64::MIN,
            f64::MIN_POSITIVE,
            5e-324,
            1e30,
            -1e30,
            1e9,
        ];
        if self.hostile {
            match self.bytes.byte() % 8 {
                0 | 1 => return SPECIAL[self.bytes.below(SPECIAL.len() as u32) as usize],
                2 => return f64::from_bits(self.bytes.long()),
                _ => {}
            }
        }
        self.bytes.between(low, high)
    }

    fn float(&mut self, low: f64, high: f64) -> f32 {
        self.value(low, high) as f32
    }

    /// A number under `count`, and now and then in the hostile profiles one that is not.
    fn index(&mut self, count: u32) -> u32 {
        if self.hostile && self.bytes.byte().is_multiple_of(16) {
            match self.bytes.byte() % 3 {
                0 => count,
                1 => u32::MAX,
                _ => count + self.bytes.below(1000),
            }
        } else {
            self.bytes.below(count)
        }
    }

    fn audio(&mut self) -> Audio {
        let frames = match self.bytes.byte() % 8 {
            0 => self.bytes.below(4),
            1 => self.bytes.below(200),
            _ => self.bytes.below(MAX_AUDIO_FRAMES),
        };
        let amplitude = if self.hostile {
            self.float(-1.0, 1.0)
        } else {
            self.bytes.between(0.0, 1.0) as f32
        };
        Audio { frames, amplitude }
    }

    /// An interleaved-sample position near the audio there can be, or anything.
    fn sample(&mut self) -> u64 {
        if self.hostile && self.bytes.byte().is_multiple_of(8) {
            match self.bytes.byte() % 3 {
                0 => u64::MAX,
                1 => i64::MAX as u64,
                _ => self.bytes.long(),
            }
        } else {
            u64::from(self.bytes.below(MAX_AUDIO_FRAMES * 2 + 64))
        }
    }

    fn effect_param(&mut self, deck: u32) -> Op {
        let row = self.params[self.bytes.below(self.params.len() as u32) as usize];
        let mut effect = row.effect;
        let mut param = row.param;
        if self.hostile && self.bytes.byte().is_multiple_of(8) {
            effect = self.index(SH_EFFECT_COUNT);
            param = self.bytes.below(130);
        }
        // Switches are on more often than a number between 0 and 1 would make them.
        let value = if row.curve == 2 && !self.hostile {
            f64::from(u8::from(!self.bytes.byte().is_multiple_of(4)))
        } else {
            self.value(row.min, row.max)
        };
        Op::EffectParam {
            deck,
            effect,
            param,
            value,
        }
    }

    fn render(&mut self) -> Op {
        let max = self.config.max_block_frames;
        let mut frames = match self.bytes.byte() % 4 {
            0 => self.bytes.below(16),
            1 => max,
            _ => self.bytes.below(max + 1),
        };
        let mut channels = if self.bytes.flag() { 2 } else { 4 };
        if self.hostile && self.bytes.byte().is_multiple_of(8) {
            match self.bytes.byte() % 3 {
                0 => channels = self.bytes.below(40),
                1 => frames = max + 1 + self.bytes.below(100),
                _ => channels = 1 + self.bytes.below(32),
            }
        }
        Op::Render { frames, channels }
    }

    fn op(&mut self, profile: Profile) -> Op {
        let decks = self.config.deck_count;
        let deck = self.index(decks);
        // The first 8 are what moves buffers and sound; `Buffers` leans on them.
        let kind = match (profile, self.bytes.byte() % 4) {
            (Profile::Buffers, 0..=2) => self.bytes.below(8),
            _ => self.bytes.below(34),
        };
        match kind {
            0 => Op::Load {
                deck,
                audio: self.audio(),
            },
            1 => {
                let first = self.audio();
                let stems = if self.bytes.flag() {
                    [first; 4]
                } else {
                    [first, self.audio(), self.audio(), self.audio()]
                };
                Op::Stems {
                    deck,
                    stems,
                    now: self.bytes.flag(),
                }
            }
            2 => Op::Unload { deck },
            3 => Op::Play {
                deck,
                on: !self.bytes.byte().is_multiple_of(4),
            },
            4 => Op::Poll {
                capacity: self.bytes.below(40),
            },
            5..=7 => self.render(),
            8 => Op::Seek {
                deck,
                sample: self.sample(),
            },
            9 => Op::Speed {
                deck,
                speed: self.float(-9.0, 9.0),
            },
            10 => Op::Speed {
                deck,
                speed: self.float(0.5, 2.0),
            },
            11 => Op::TempoSpeed {
                deck,
                speed: self.float(0.5, 2.0),
            },
            12 => Op::KeyLock {
                deck,
                on: self.bytes.flag(),
            },
            13 => {
                let (mut start, mut end) = (self.sample(), self.sample());
                if !self.hostile {
                    start &= !1;
                    end = start + 2 + u64::from(self.bytes.below(4000) & !1);
                }
                Op::Loop {
                    deck,
                    active: !self.bytes.byte().is_multiple_of(4),
                    start,
                    end,
                }
            }
            14 => Op::StemGain {
                deck,
                stem: self.index(4),
                gain: self.float(0.0, 1.0),
            },
            15 => Op::MasterGain {
                deck,
                gain: self.float(0.0, 1.0),
            },
            16 => Op::Cue {
                deck,
                on: self.bytes.flag(),
            },
            17..=20 => self.effect_param(deck),
            21 => Op::EffectTempo {
                deck,
                bpm: self.value(60.0, 200.0),
            },
            22 => Op::Grid {
                deck,
                has_grid: self.bytes.flag(),
                anchor_sec: self.value(-5.0, 5.0),
                beat_period_sec: self.value(0.2, 1.5),
            },
            23 => Op::ResetEffect {
                deck,
                effect: if self.bytes.flag() {
                    SH_ALL_EFFECTS
                } else {
                    self.index(SH_EFFECT_COUNT)
                },
            },
            24 => Op::MasterCue {
                on: self.bytes.flag(),
            },
            25 => Op::HeadphoneMix {
                set: self.bytes.flag(),
                cue: self.float(0.0, 1.0),
                master: self.float(0.0, 1.0),
            },
            26 => Op::TapArm {
                on: self.bytes.flag(),
            },
            27 => Op::TapRead {
                frames: self.bytes.below(2000),
            },
            28 => Op::Query {
                capacity: self.bytes.below(500),
            },
            29 if self.hostile => Op::BadBuffer {
                deck,
                kind: [
                    BadBuffer::NullSamples,
                    BadBuffer::OddCount,
                    BadBuffer::ZeroId,
                    BadBuffer::Misaligned,
                    BadBuffer::TooLong,
                    BadBuffer::IdStillOut,
                    BadBuffer::RepeatedStemIds,
                    BadBuffer::NullStems,
                ][self.bytes.below(8) as usize],
            },
            30 if profile == Profile::Buffers => Op::Flood {
                count: 4000 + self.bytes.below(200),
                deck,
            },
            _ => self.render(),
        }
    }
}

fn effect_params() -> Vec<sh_effect_param_info> {
    let blank = sh_effect_param_info {
        effect: 0,
        param: 0,
        min: 0.0,
        max: 0.0,
        def: 0.0,
        curve: 0,
    };
    let mut rows = vec![blank; 64];
    let mut total = 0;
    // SAFETY: room for 64 rows.
    let code = unsafe { sh_effect_params(rows.as_mut_ptr(), 64, &mut total) };
    assert_eq!(code, SH_OK);
    rows.truncate(total as usize);
    rows
}

/// A small engine; in the hostile profiles also other rates, deck counts and tunables at the ends of their ranges.
fn config(bytes: &mut Bytes<'_>, hostile: bool) -> sh_engine_config {
    let mut config = sh_engine_config {
        deck_count: 1 + bytes.below(4),
        max_block_frames: 1 + bytes.below(4800),
        tap_ring_frames: 1 + bytes.below(8000),
        ..Default::default()
    };
    if !hostile {
        return config;
    }
    config.sample_rate = [48_000, 48_000, 44_100, 8_000, 96_000][bytes.below(5) as usize];
    if bytes.byte().is_multiple_of(16) {
        config.deck_count = bytes.below(SH_MAX_DECKS + 2);
    }
    let o = &mut config.options;
    match bytes.byte() % 8 {
        0 => {
            o.key_lock_window_frames = 4 + 2 * bytes.below(40);
            o.key_lock_search_frames = bytes.below(8);
            o.key_lock_correlation_decimation = 1 + bytes.below(o.key_lock_window_frames / 2);
            o.key_lock_min_speed = 0.0;
            o.key_lock_max_speed = 64.0;
        }
        1 => {
            o.varispeed_max_speed = [1.0, 64.0][bytes.below(2) as usize];
            o.varispeed_sinc_taps = 1 + bytes.below(64);
            o.varispeed_sinc_phases = 1 + bytes.below(64);
            o.varispeed_sinc_cutoff = 0.0;
        }
        2 => {
            o.loop_fade_ms = [0.0, 1000.0][bytes.below(2) as usize];
            o.flanger_min_delay_ms = 1000.0;
            o.flanger_max_delay_ms = 0.0;
            o.flanger_feedback = -1.0;
            o.filter_resonance = 100.0;
            o.filter_max_hz = 192_000.0;
        }
        3 => {
            o.reverb_min_seconds = 600.0;
            o.reverb_max_seconds = 600.0;
            o.reverb_damping = 1.0;
            o.filter_min_hz = 0.0;
            o.filter_max_hz = 3.0;
            o.timing_enabled = 0;
        }
        _ => {}
    }
    config
}

/// The engine config and the calls these bytes stand for.
pub fn decode(profile: Profile, data: &[u8]) -> (sh_engine_config, Vec<Op>) {
    let hostile = profile != Profile::Tame;
    let mut bytes = Bytes(data);
    let config = config(&mut bytes, hostile);
    let mut decoder = Decoder {
        bytes,
        hostile,
        config,
        params: effect_params(),
    };
    let mut ops = Vec::new();
    let (mut frames, mut floods, mut loans) = (0_u64, 0, 0_u64);
    while !decoder.bytes.0.is_empty() && ops.len() < MAX_OPS {
        let op = decoder.op(profile);
        match &op {
            Op::Render { frames: more, .. } => {
                if frames + u64::from(*more) > MAX_RENDERED_FRAMES {
                    continue;
                }
                frames += u64::from(*more);
            }
            Op::Flood { .. } => {
                if floods == MAX_FLOODS {
                    continue;
                }
                floods += 1;
            }
            Op::Load { .. } | Op::Stems { .. } => {
                if loans >= MAX_LOANS {
                    continue;
                }
                loans += if matches!(op, Op::Load { .. }) { 1 } else { 4 };
            }
            _ => {}
        }
        ops.push(op);
    }
    (config, ops)
}

/// Makes the calls on a new engine, and returns it at the end of its run with every buffer back.
fn play(config: sh_engine_config, ops: &[Op], rules: Rules) -> Option<Host> {
    let mut host = Host::new(config, rules)?;
    for op in ops {
        host.apply(op);
    }
    host.finish();
    Some(host)
}

/// One fuzz input. Panics on any broken rule.
///
/// The calls run twice, on two engines, with released buffers poisoned differently: the output must be the same to the
/// bit. A difference is a read of a released buffer, or an engine that does not repeat itself.
pub fn run(profile: Profile, data: &[u8]) -> Stats {
    let (config, ops) = decode(profile, data);
    let bounded_output = profile == Profile::Tame;
    let rules = |poison| Rules {
        poison,
        bounded_output,
    };
    let Some(first) = play(config, &ops, rules(f32::NAN)) else {
        return Stats::default();
    };
    let second = play(config, &ops, rules(OTHER_POISON)).expect("the same config twice");
    let differs = first
        .output
        .iter()
        .zip(&second.output)
        // Which of two not-a-numbers comes through an addition is not promised.
        .position(|(a, b)| a.to_bits() != b.to_bits() && !(a.is_nan() && b.is_nan()));
    assert_eq!(
        (first.output.len(), differs),
        (second.output.len(), None),
        "two runs of the same calls differ: a late read of a released buffer, or output that does not repeat"
    );
    first.stats
}
