//! The six scenarios of `tests/Sholto.App.Audio.Golden/Scenarios.cs`, order for order, against the C# fixtures there:
//! bit for bit, and the filter within 1e-4. The signals are `Signal.cs`'s, which need the maths library and so cannot
//! be written in the scripts' generators.

mod engine_support;

use std::cmp::Ordering;

use engine_support::*;
use sholto_engine::abi::*;

const FIXTURES: &str = concat!(
    env!("CARGO_MANIFEST_DIR"),
    "/../../tests/Sholto.App.Audio.Golden/Fixtures"
);

/// `OfflineRenderer.FramesPerBuffer`.
const BLOCK: u64 = 4096;

fn tone_stack(seconds: f64, low: f64, mid: f64, high: f64, seed: i64) -> &'static [f32] {
    let frames = (seconds * 48_000.0).round() as usize;
    let mut samples = Vec::with_capacity(frames * 2);
    let mut lcg = (seed * 2_654_435_761 + 1) as u32;
    let pi = std::f64::consts::PI;
    for i in 0..frames {
        let t = i as f64 / 48_000.0;
        let low_part = 0.22 * (2.0 * pi * low * t).sin();
        let high_part = 0.10 * (2.0 * pi * high * t).sin();
        let core = low_part + 0.18 * (2.0 * pi * mid * t).sin() + high_part;
        lcg = lcg.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
        let noise = (f64::from(lcg >> 8) / f64::from(1_u32 << 24) - 0.5) * 0.02;
        let left = core + noise;
        let right = low_part + 0.18 * (2.0 * pi * mid * t + 0.35).sin() + high_part + noise;
        samples.push(left as f32);
        samples.push(right as f32);
    }
    leak(samples)
}

fn deck_a(seconds: f64) -> &'static [f32] {
    tone_stack(seconds, 110.0, 1200.0, 7500.0, 1)
}

/// A session: an engine and what has been rendered.
struct Session {
    engine: Engine,
    out: Vec<f32>,
}

impl Session {
    fn new() -> Self {
        Self {
            engine: Engine::new(),
            out: Vec::new(),
        }
    }

    /// `Deck.Load` then `Deck.Play`: speed at the fader's 1 and Key lock on, as `KeyLockOptions` starts.
    fn load_and_play(&mut self, deck: u32, track: &'static [f32]) {
        self.engine.load(deck, track);
        self.engine.speed(deck, 1.0);
        self.engine.key_lock(deck, true);
        self.engine.play(deck, true);
    }

    fn advance(&mut self, seconds: f64) {
        let mut frames = (seconds * 48_000.0).round() as u64;
        while frames > 0 {
            let block = frames.min(BLOCK);
            frames -= block;
            let rendered = self.engine.render(block as usize);
            self.out.extend(rendered);
        }
    }

    fn compare(&self, fixture: &str, tolerance: f32) {
        let expected = read_wav(&format!("{FIXTURES}/{fixture}"));
        assert_eq!(self.out.len(), expected.len(), "{fixture}: length");
        let apart = |(a, b): (&f32, &f32)| {
            let distance = (a - b).abs();
            let near = matches!(
                distance.partial_cmp(&tolerance),
                Some(Ordering::Less | Ordering::Equal)
            );
            a != b && !near
        };
        let first = self.out.iter().zip(&expected).position(apart);
        let count = self
            .out
            .iter()
            .zip(&expected)
            .filter(|&pair| apart(pair))
            .count();
        if let Some(at) = first {
            panic!(
                "{fixture}: {count} samples differ, first at sample {at}: {} against {}",
                self.out[at], expected[at]
            );
        }
    }
}

/// The samples of a float WAV as `WavWriter.cs` writes it: a 44-byte header.
fn read_wav(path: &str) -> Vec<f32> {
    let bytes = std::fs::read(path).unwrap_or_else(|e| panic!("{path}: {e}"));
    assert_eq!(&bytes[36..40], b"data", "{path}: not the expected layout");
    bytes[44..]
        .chunks_exact(4)
        .map(|b| f32::from_le_bytes([b[0], b[1], b[2], b[3]]))
        .collect()
}

#[test]
fn gain_and_crossfade() {
    let mut session = Session::new();
    session.load_and_play(0, deck_a(2.0));
    session.load_and_play(1, tone_stack(2.0, 160.0, 1800.0, 6000.0, 2));
    let faders = |session: &Session, one: f32, two: f32| {
        session.engine.gain(0, one);
        session.engine.gain(1, two);
    };
    let centre = std::f32::consts::FRAC_1_SQRT_2;
    for (one, two) in [(1.0, 0.0), (0.35, 0.0), (centre, centre), (0.0, 1.0)] {
        faders(&session, one, two);
        session.advance(0.15);
    }
    session.compare("gain_crossfade.wav", 0.0);
}

#[test]
fn eq_bands() {
    let mut session = Session::new();
    session.load_and_play(0, deck_a(1.5));
    // `Deck.SetEq(band, knob)` sends the knob times two.
    let eq = |session: &Session, band, knob: f32| {
        session.engine.effect(0, 1, band, f64::from(knob * 2.0));
    };
    session.advance(0.12);
    eq(&session, 0, 0.0);
    session.advance(0.12);
    eq(&session, 0, 0.5);
    eq(&session, 1, 0.0);
    session.advance(0.12);
    eq(&session, 1, 0.5);
    eq(&session, 2, 0.0);
    session.advance(0.12);
    eq(&session, 2, 1.0);
    session.advance(0.12);
    session.compare("eq.wav", 0.0);
}

#[test]
fn filter_sweep() {
    let mut session = Session::new();
    session.load_and_play(0, deck_a(1.5));
    for position in [0.5, 0.0, 0.5, 1.0] {
        session.engine.effect(0, 9, 0, position);
        session.advance(0.12);
    }
    session.compare("filter.wav", 1e-4);
}

#[test]
fn echo_on_off() {
    let mut session = Session::new();
    session.load_and_play(0, deck_a(1.5));
    session.advance(0.1);
    // `Deck.SetEcho(true)`: the tempo, then the switch.
    let engine = &session.engine;
    // SAFETY: a live handle.
    engine.order(|e| unsafe { sh_deck_set_effect_tempo(e, 0, 128.0, NULL) });
    engine.effect(0, 2, 0, 1.0);
    session.advance(0.5);
    session.engine.effect(0, 2, 0, 0.0);
    session.advance(0.4);
    session.compare("echo.wav", 0.0);
}

#[test]
fn pad_fx() {
    let mut session = Session::new();
    session.load_and_play(0, deck_a(1.5));
    // Roll, TRANS, reverb, flanger.
    for effect in [3, 5, 6, 7] {
        session.engine.effect(0, effect, 0, 1.0);
        session.advance(0.25);
        session.engine.effect(0, effect, 0, 0.0);
    }
    session.compare("pad_fx.wav", 0.0);
}

#[test]
fn scratch() {
    let mut session = Session::new();
    session.load_and_play(0, deck_a(2.0));
    session.advance(0.1);
    // `DeckScratch.ScratchRate`: Key lock off, then the platter's speed.
    session.engine.key_lock(0, false);
    session.engine.speed(0, -1.0);
    session.advance(0.15);
    session.engine.speed(0, 2.0);
    session.advance(0.15);
    // `EndScratch`: the fader's speed, Key lock back, and a seek to where the scratch left the deck. The time goes
    // through ticks of 100 ns, and SoundFlow's player turns it back into a sample in single precision, truncating.
    session.engine.speed(0, 1.0);
    session.engine.key_lock(0, true);
    let frame = session.engine.state(0).position as u64 / 2;
    let ticks = (frame as f64 / 48_000.0 * 1e7) as u64;
    let seconds = (ticks as f64 / 1e7) as f32;
    let state = session.engine.state(0);
    let duration = (state.length / 2) as f32 / 48_000.0;
    let sample = (seconds / duration * state.length as f32) as u64 & !1;
    session.engine.seek(0, sample);
    session.advance(0.1);
    session.compare("scratch.wav", 0.0);
}
