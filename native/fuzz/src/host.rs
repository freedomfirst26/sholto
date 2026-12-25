//! A host of one engine: it makes the call an [`Op`] names through the C interface and panics when the answer breaks a
//! rule of `docs/plans/rust-engine/frozen/abi.md` or an invariant of the engine.

#![allow(dead_code)]

use std::ffi::c_char;

use sholto_engine::abi::*;

use super::loans::Loans;

/// `queue::ORDER_CAPACITY`.
const ORDER_RING: u32 = 4096;
/// Written past the end of every output buffer, to see that nothing writes there.
const GUARD: f32 = 1234.5;
const GUARD_LEN: usize = 8;
/// Rows of `sh_effect_params`, at most.
const PARAM_ROWS: usize = 64;

/// The samples of one buffer: a saw, so that neighbouring read positions differ.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Audio {
    pub frames: u32,
    pub amplitude: f32,
}

impl Audio {
    fn samples(self) -> Vec<f32> {
        (0..self.frames as usize * 2)
            .map(|i| {
                let phase = ((i / 2) % 97) as f32 / 48.0 - 1.0;
                if i % 2 == 0 {
                    self.amplitude * phase
                } else {
                    -self.amplitude * phase
                }
            })
            .collect()
    }
}

/// A buffer the engine has to refuse.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum BadBuffer {
    NullSamples,
    OddCount,
    ZeroId,
    Misaligned,
    TooLong,
    IdStillOut,
    RepeatedStemIds,
    NullStems,
}

/// One call, or a short run of one call.
#[derive(Clone, Debug, PartialEq)]
pub enum Op {
    Load {
        deck: u32,
        audio: Audio,
    },
    Stems {
        deck: u32,
        stems: [Audio; 4],
        now: bool,
    },
    BadBuffer {
        deck: u32,
        kind: BadBuffer,
    },
    Unload {
        deck: u32,
    },
    Play {
        deck: u32,
        on: bool,
    },
    Seek {
        deck: u32,
        sample: u64,
    },
    Speed {
        deck: u32,
        speed: f32,
    },
    TempoSpeed {
        deck: u32,
        speed: f32,
    },
    KeyLock {
        deck: u32,
        on: bool,
    },
    Loop {
        deck: u32,
        active: bool,
        start: u64,
        end: u64,
    },
    StemGain {
        deck: u32,
        stem: u32,
        gain: f32,
    },
    MasterGain {
        deck: u32,
        gain: f32,
    },
    Cue {
        deck: u32,
        on: bool,
    },
    EffectParam {
        deck: u32,
        effect: u32,
        param: u32,
        value: f64,
    },
    EffectTempo {
        deck: u32,
        bpm: f64,
    },
    Grid {
        deck: u32,
        has_grid: bool,
        anchor_sec: f64,
        beat_period_sec: f64,
    },
    ResetEffect {
        deck: u32,
        effect: u32,
    },
    MasterCue {
        on: bool,
    },
    HeadphoneMix {
        set: bool,
        cue: f32,
        master: f32,
    },
    TapArm {
        on: bool,
    },
    TapRead {
        frames: u32,
    },
    Render {
        frames: u32,
        channels: u32,
    },
    Poll {
        capacity: u32,
    },
    /// Orders without a render in between, to fill the ring.
    Flood {
        count: u32,
        deck: u32,
    },
    /// The calls that only read, and every call with no engine.
    Query {
        capacity: u32,
    },
}

/// What a deck's block says.
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct DeckNow {
    pub position_bits: u64,
    pub playing: u64,
    pub loaded: u64,
    pub length: u64,
    pub stretched: u64,
}

/// What happened, so that a test can tell that it did not run empty.
#[derive(Clone, Copy, Debug, Default)]
pub struct Stats {
    pub renders: u64,
    pub frames: u64,
    pub lent: u64,
    pub released: u64,
    pub queue_full: u64,
}

/// How to make and judge a [`Host`].
#[derive(Clone, Copy, Debug)]
pub struct Rules {
    /// What a released buffer is filled with.
    pub poison: f32,
    /// Every sample of every render must be finite and at or under the limiter ceiling. Only for orders whose values
    /// are all in their ranges.
    pub bounded_output: bool,
}

impl Default for Rules {
    fn default() -> Self {
        Self {
            poison: f32::NAN,
            bounded_output: true,
        }
    }
}

pub struct Host {
    engine: *mut sh_engine,
    config: sh_engine_config,
    rules: Rules,
    loans: Loans,
    ceiling: f32,
    /// The last number handed out for each deck, and for the buses.
    deck_seq: Vec<u64>,
    bus_seq: u64,
    /// Every sample rendered, in order.
    pub output: Vec<f32>,
    pub stats: Stats,
}

impl Host {
    /// `None` when the engine refuses the config (never with a panic).
    pub fn new(config: sh_engine_config, rules: Rules) -> Option<Self> {
        let mut engine = std::ptr::null_mut();
        // SAFETY: both pointers are to live locals.
        let code = unsafe { sh_engine_create(&config, &mut engine) };
        assert_ne!(code, SH_ERR_PANIC, "sh_engine_create panicked: {config:?}");
        if code != SH_OK {
            assert!(engine.is_null(), "a failed create left a handle");
            return None;
        }
        Some(Self {
            engine,
            config,
            rules,
            loans: Loans::new(rules.poison),
            ceiling: 10.0_f64.powf(f64::from(config.limiter_ceiling_db) / 20.0) as f32,
            deck_seq: vec![0; config.deck_count as usize],
            bus_seq: 0,
            output: Vec::new(),
            stats: Stats::default(),
        })
    }

    pub fn config(&self) -> &sh_engine_config {
        &self.config
    }

    pub fn outstanding_loans(&self) -> usize {
        self.loans.outstanding()
    }

    pub fn deck(&self, deck: u32) -> DeckNow {
        // SAFETY: a live handle and a deck it has; this thread is the only renderer, so nothing writes now.
        let state = unsafe { sh_deck_state_ptr(self.engine, deck).read() };
        DeckNow {
            position_bits: state.position_bits,
            playing: state.playing,
            loaded: state.loaded,
            length: state.length_samples,
            stretched: state.stretched,
        }
    }

    pub fn decks(&self) -> Vec<DeckNow> {
        (0..self.config.deck_count)
            .map(|deck| self.deck(deck))
            .collect()
    }

    fn engine_state(&self) -> sh_engine_state {
        // SAFETY: a live handle; nothing renders on another thread.
        unsafe { sh_engine_state_ptr(self.engine).read() }
    }

    fn fault_text(&self) -> String {
        let mut text = [0 as c_char; 512];
        // SAFETY: a live handle and room for the length given.
        unsafe { sh_fault_text(self.engine, text.as_mut_ptr(), text.len() as u32) };
        text.iter()
            .take_while(|&&c| c != 0)
            .map(|&c| c as u8 as char)
            .collect()
    }

    /// No call here may panic inside the library or find the engine faulted.
    fn sound(&self, code: i32, what: &str) -> i32 {
        assert!(
            code != SH_ERR_PANIC && code != SH_ERR_FAULTED,
            "{what} returned {code}; fault: {}",
            self.fault_text()
        );
        code
    }

    /// Judges an order that lends nothing and remembers its number.
    fn ordered(&mut self, deck: Option<u32>, valid: bool, code: i32, seq: u64, what: &Op) {
        self.sound(code, "an order");
        if !valid {
            assert_eq!(code, SH_ERR_ARG, "{what:?} was not refused");
            return;
        }
        match code {
            SH_OK => match deck {
                Some(deck) => self.deck_seq[deck as usize] = seq,
                None => self.bus_seq = seq,
            },
            SH_ERR_QUEUE_FULL => self.stats.queue_full += 1,
            _ => panic!("{what:?} returned {code}"),
        }
    }

    /// Judges a call that lends `ids`.
    fn lending(&mut self, deck: u32, ids: &[u64], code: i32, seq: u64, what: &str) {
        self.sound(code, what);
        let over = self.loans.outstanding() + ids.len() > SH_MAX_BORROWED_BUFFERS as usize;
        match code {
            SH_OK => {
                assert!(deck < self.config.deck_count, "{what}: no such deck taken");
                assert!(!over, "{what}: more buffers out than the limit");
                self.deck_seq[deck as usize] = seq;
                self.stats.lent += ids.len() as u64;
                for &id in ids {
                    self.loans.lent(id);
                }
                return;
            }
            SH_ERR_ARG => assert!(deck >= self.config.deck_count, "{what}: refused"),
            SH_ERR_STATE => assert!(over, "{what}: refused with room to spare"),
            SH_ERR_QUEUE_FULL => self.stats.queue_full += 1,
            _ => panic!("{what} returned {code}"),
        }
        for &id in ids {
            self.loans.refused(id);
        }
    }

    pub fn apply(&mut self, op: &Op) {
        let decks = self.config.deck_count;
        let engine = self.engine;
        let mut seq = 0;
        let out_seq = &raw mut seq;
        // Every order below: a live handle, and a number written to a live local.
        match *op {
            Op::Load { deck, audio } => {
                let buffer = self.loans.offer(audio.samples());
                // SAFETY: the buffer stays allocated and unwritten until `Loans` hears that it is back.
                let code = unsafe { sh_deck_load_track(engine, deck, buffer, out_seq) };
                self.lending(deck, &[buffer.id], code, seq, "load");
            }
            Op::Stems { deck, stems, now } => {
                let buffers = stems.map(|audio| self.loans.offer(audio.samples()));
                // SAFETY: as for a load, for each of the four.
                let code = unsafe {
                    sh_deck_switch_to_stems(engine, deck, buffers.as_ptr(), u32::from(now), out_seq)
                };
                let ids = buffers.map(|buffer| buffer.id);
                self.lending(deck, &ids, code, seq, "switch to stems");
            }
            Op::BadBuffer { deck, kind } => self.bad_buffer(deck, kind),
            Op::Unload { deck } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_unload(engine, deck, out_seq) };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::Play { deck, on } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_play(engine, deck, u32::from(on), out_seq) };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::Seek { deck, sample } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_seek(engine, deck, sample, out_seq) };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::Speed { deck, speed } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_set_speed(engine, deck, speed, out_seq) };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::TempoSpeed { deck, speed } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_set_tempo_speed(engine, deck, speed, out_seq) };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::KeyLock { deck, on } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_set_key_lock(engine, deck, u32::from(on), out_seq) };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::Loop {
                deck,
                active,
                start,
                end,
            } => {
                let active = u32::from(active);
                // SAFETY: as above.
                let code = unsafe { sh_deck_set_loop(engine, deck, active, start, end, out_seq) };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::StemGain { deck, stem, gain } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_set_stem_gain(engine, deck, stem, gain, out_seq) };
                self.ordered(Some(deck), deck < decks && stem < 4, code, seq, op);
            }
            Op::MasterGain { deck, gain } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_set_master_gain(engine, deck, gain, out_seq) };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::Cue { deck, on } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_set_cue(engine, deck, u32::from(on), out_seq) };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::EffectParam {
                deck,
                effect,
                param,
                value,
            } => {
                // SAFETY: as above.
                let code = unsafe {
                    sh_deck_set_effect_param(engine, deck, effect, param, value, out_seq)
                };
                let valid = deck < decks && effect < SH_EFFECT_COUNT;
                self.ordered(Some(deck), valid, code, seq, op);
            }
            Op::EffectTempo { deck, bpm } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_set_effect_tempo(engine, deck, bpm, out_seq) };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::Grid {
                deck,
                has_grid,
                anchor_sec,
                beat_period_sec,
            } => {
                let has_grid = u32::from(has_grid);
                // SAFETY: as above.
                let code = unsafe {
                    sh_deck_set_grid(engine, deck, has_grid, anchor_sec, beat_period_sec, out_seq)
                };
                self.ordered(Some(deck), deck < decks, code, seq, op);
            }
            Op::ResetEffect { deck, effect } => {
                // SAFETY: as above.
                let code = unsafe { sh_deck_reset_effect(engine, deck, effect, out_seq) };
                let known = effect < SH_EFFECT_COUNT || effect == SH_ALL_EFFECTS;
                self.ordered(Some(deck), deck < decks && known, code, seq, op);
            }
            Op::MasterCue { on } => {
                // SAFETY: as above.
                let code = unsafe { sh_bus_set_master_cue(engine, u32::from(on), out_seq) };
                self.ordered(None, true, code, seq, op);
            }
            Op::HeadphoneMix { set, cue, master } => {
                let set = u32::from(set);
                // SAFETY: as above.
                let code = unsafe { sh_bus_set_headphone_mix(engine, set, cue, master, out_seq) };
                self.ordered(None, true, code, seq, op);
            }
            Op::TapArm { on } => {
                // SAFETY: as above.
                let code = unsafe { sh_tap_arm(engine, u32::from(on), out_seq) };
                self.ordered(None, true, code, seq, op);
            }
            Op::TapRead { frames } => {
                let mut stereo = vec![0.0_f32; frames as usize * 2];
                let mut read = 0;
                // SAFETY: a live handle and room for `2 * frames` floats.
                let code = unsafe { sh_tap_read(engine, stereo.as_mut_ptr(), frames, &mut read) };
                assert_eq!(self.sound(code, "tap read"), SH_OK);
                assert!(read <= frames, "the tap gave more than there was room for");
            }
            Op::Render { frames, channels } => self.render(frames, channels),
            Op::Poll { capacity } => {
                self.poll(capacity);
            }
            Op::Flood { count, deck } => {
                let mut accepted = 0;
                for index in 0..count {
                    let on = index % 2 == 0;
                    // SAFETY: as above.
                    let code = unsafe { sh_deck_set_cue(engine, deck, u32::from(on), out_seq) };
                    accepted += u32::from(code == SH_OK);
                    self.ordered(Some(deck), deck < decks, code, seq, op);
                }
                assert!(accepted <= ORDER_RING, "the order ring took {accepted}");
            }
            Op::Query { capacity } => self.query(capacity),
        }
    }

    fn bad_buffer(&mut self, deck: u32, kind: BadBuffer) {
        let audio = Audio {
            frames: 4,
            amplitude: 0.5,
        };
        let engine = self.engine;
        let good = self.loans.offer(audio.samples());
        let mut bad = good;
        match kind {
            BadBuffer::NullSamples => bad.samples = std::ptr::null(),
            BadBuffer::OddCount => bad.sample_count = 7,
            BadBuffer::ZeroId => bad.id = 0,
            // Never read: the engine must refuse it on sight.
            BadBuffer::Misaligned => bad.samples = good.samples.wrapping_byte_add(1),
            BadBuffer::TooLong => bad.sample_count = u64::MAX - 1,
            BadBuffer::IdStillOut => {
                let Some(id) = self.loans.an_id_still_out() else {
                    self.loans.refused(good.id);
                    return;
                };
                bad.id = id;
            }
            BadBuffer::RepeatedStemIds | BadBuffer::NullStems => {}
        }
        let four = [bad; 4];
        let code = match kind {
            BadBuffer::RepeatedStemIds | BadBuffer::NullStems => {
                let stems = if kind == BadBuffer::NullStems {
                    std::ptr::null()
                } else {
                    four.as_ptr()
                };
                // SAFETY: null or four structs over a live buffer.
                unsafe { sh_deck_switch_to_stems(engine, deck, stems, 1, std::ptr::null_mut()) }
            }
            // SAFETY: the engine has to refuse this buffer without reading it.
            _ => unsafe { sh_deck_load_track(engine, deck, bad, std::ptr::null_mut()) },
        };
        self.sound(code, "a bad buffer");
        // A full set of loans is found before a repeated id.
        let full = self.loans.outstanding() + 4 > SH_MAX_BORROWED_BUFFERS as usize;
        let expected = code == SH_ERR_ARG || (code == SH_ERR_STATE && full);
        assert!(expected, "{kind:?} returned {code}");
        self.loans.refused(good.id);
    }

    fn render(&mut self, frames: u32, channels: u32) {
        let valid = (1..=32).contains(&channels) && frames <= self.config.max_block_frames;
        let len = if valid {
            frames as usize * channels as usize
        } else {
            0
        };
        let mut out = vec![GUARD; len + GUARD_LEN];
        // SAFETY: a live handle; a valid call has room for `frames * channels`, any other is refused unwritten.
        let code = unsafe { sh_render(self.engine, out.as_mut_ptr(), frames, channels) };
        self.sound(code, "render");
        assert!(
            out[len..].iter().all(|&s| s == GUARD),
            "render wrote past the end of the buffer"
        );
        if !valid {
            assert_eq!(code, SH_ERR_ARG, "render({frames}, {channels})");
            return;
        }
        assert_eq!(code, SH_OK, "render({frames}, {channels})");
        out.truncate(len);
        if self.rules.bounded_output {
            let ceiling = self.ceiling;
            if let Some(index) = out.iter().position(|s| !s.is_finite() || s.abs() > ceiling) {
                panic!(
                    "sample {index} of a render of {frames} x {channels} is {}: not finite (a late read of a \
                     released buffer shows as NaN) or above the ceiling {ceiling}",
                    out[index]
                );
            }
        }
        self.output.extend_from_slice(&out);
        self.stats.renders += 1;
        self.stats.frames += u64::from(frames);
        self.check_state();
    }

    /// What must hold after any render.
    fn check_state(&self) {
        let engine = self.engine_state();
        assert_eq!(engine.faulted, 0, "faulted: {}", self.fault_text());
        assert_eq!(engine.orders_dropped, 0, "an order was dropped");
        assert_eq!(engine.stamp_sequence % 2, 0);
        assert!(engine.applied_seq >= self.bus_seq, "a bus order is waiting");
        // A read may run one step of the top speed past the end (and the next one stops there).
        let slack = 2.0 * self.config.options.varispeed_max_speed + 4.0;
        for deck in 0..self.config.deck_count {
            // SAFETY: a live handle and a deck it has; nothing renders now.
            let state = unsafe { sh_deck_state_ptr(self.engine, deck).read() };
            let position = f64::from_bits(state.position_bits);
            assert!(state.loaded <= 2 && state.playing <= 1);
            assert!(
                state.loaded != 0 || (state.playing == 0 && position == 0.0),
                "an empty deck plays or has a position"
            );
            assert!(
                position >= 0.0 && position <= state.length_samples as f64 + slack,
                "deck {deck} is at {position} of {}",
                state.length_samples
            );
            assert!(
                state.applied_seq >= self.deck_seq[deck as usize],
                "an order of deck {deck} is waiting"
            );
        }
    }

    /// Reads events once and returns how many there were.
    fn poll(&mut self, capacity: u32) -> u32 {
        let mut events = vec![sh_event::default(); capacity as usize];
        let mut count = 0;
        // SAFETY: a live handle and room for `capacity`.
        let code =
            unsafe { sh_events_poll(self.engine, events.as_mut_ptr(), capacity, &mut count) };
        assert_eq!(self.sound(code, "poll"), SH_OK);
        assert!(count <= capacity);
        for event in events.iter().take(count as usize) {
            match event.kind {
                SH_EV_BUFFER_RELEASED => {
                    self.loans.released(event.a);
                    self.stats.released += 1;
                }
                SH_EV_END_OF_TRACK => assert!(event.deck < self.config.deck_count),
                _ => panic!("unexpected event {event:?}; fault: {}", self.fault_text()),
            }
        }
        count
    }

    fn query(&mut self, capacity: u32) {
        let mut rows = vec![
            sh_effect_param_info {
                effect: 0,
                param: 0,
                min: 0.0,
                max: 0.0,
                def: 0.0,
                curve: 0,
            };
            (capacity as usize).min(PARAM_ROWS)
        ];
        let mut total = 0;
        // SAFETY: room for as many rows as said.
        let code = unsafe { sh_effect_params(rows.as_mut_ptr(), rows.len() as u32, &mut total) };
        assert_eq!(code, SH_OK);

        let mut durations = vec![0_u64; capacity as usize];
        let mut gaps = vec![0_u64; capacity as usize];
        let mut max_ms = [0.0_f64; 2];
        // SAFETY: a live handle, room for `capacity` counts in each and for 2 maxima.
        let code = unsafe {
            sh_timing_snapshot(
                self.engine,
                durations.as_mut_ptr(),
                capacity,
                gaps.as_mut_ptr(),
                capacity,
                max_ms.as_mut_ptr(),
            )
        };
        assert_eq!(self.sound(code, "timing snapshot"), SH_OK);
        assert!(!self.fault_text().contains("panic"));

        let null = std::ptr::null_mut();
        // SAFETY: a null engine is allowed everywhere and refused.
        unsafe {
            assert_eq!(sh_deck_play(null, 0, 1, std::ptr::null_mut()), SH_ERR_ARG);
            assert_eq!(sh_render(null, std::ptr::null_mut(), 0, 2), SH_ERR_ARG);
            assert!(sh_engine_state_ptr(null).is_null());
            assert!(sh_deck_state_ptr(self.engine, self.config.deck_count).is_null());
        }
    }

    /// The end of a run: every buffer must come back once the orders are applied and the decks are empty.
    pub fn finish(&mut self) {
        // Empties the order ring, so that the unloads fit.
        self.render(0, 2);
        for deck in 0..self.config.deck_count {
            self.apply(&Op::Unload { deck });
        }
        self.render(64.min(self.config.max_block_frames), 2);
        while self.poll(128) > 0 {}
        assert_eq!(
            self.loans.outstanding(),
            0,
            "buffers never came back from empty decks"
        );
    }
}

impl Drop for Host {
    fn drop(&mut self) {
        // SAFETY: the handle is ours and not used again. `loans` is dropped after this.
        unsafe { sh_engine_destroy(self.engine) };
    }
}
