//! Twin of `tests/Sholto.App.Audio.Golden/DeterminismTests.cs`: the same timeline gives the same bytes, in one process
//! and in two. The scenarios are those of `engine_golden.rs`, order for order.

mod engine_support;

use engine_support::*;
use sholto_engine::abi::*;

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
}

fn gain_and_crossfade() -> Vec<f32> {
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
    session.out
}

fn eq_bands() -> Vec<f32> {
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
    session.out
}

fn filter_sweep() -> Vec<f32> {
    let mut session = Session::new();
    session.load_and_play(0, deck_a(1.5));
    for position in [0.5, 0.0, 0.5, 1.0] {
        session.engine.effect(0, 9, 0, position);
        session.advance(0.12);
    }
    session.out
}

fn echo_on_off() -> Vec<f32> {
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
    session.out
}

fn pad_fx() -> Vec<f32> {
    let mut session = Session::new();
    session.load_and_play(0, deck_a(1.5));
    // Roll, TRANS, reverb, flanger.
    for effect in [3, 5, 6, 7] {
        session.engine.effect(0, effect, 0, 1.0);
        session.advance(0.25);
        session.engine.effect(0, effect, 0, 0.0);
    }
    session.out
}

fn scratch() -> Vec<f32> {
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
    session.out
}

type Render = fn() -> Vec<f32>;

const SCENARIOS: [(&str, Render); 6] = [
    ("gain_and_crossfade", gain_and_crossfade),
    ("eq_bands", eq_bands),
    ("filter_sweep", filter_sweep),
    ("echo_on_off", echo_on_off),
    ("pad_fx", pad_fx),
    ("scratch", scratch),
];

fn bytes(samples: &[f32]) -> Vec<u8> {
    samples.iter().flat_map(|s| s.to_le_bytes()).collect()
}

#[test]
fn two_renders_of_each_scenario_in_one_process_are_byte_identical() {
    for (name, render) in SCENARIOS {
        assert!(bytes(&render()) == bytes(&render()), "{name}");
    }
}

/// The test runs itself again, twice; a child finds the file to write in the environment.
#[test]
fn two_processes_render_the_same_bytes() -> std::io::Result<()> {
    const OUTPUT: &str = "SHOLTO_PARITY_RENDER";
    let everything = || -> Vec<u8> {
        SCENARIOS
            .iter()
            .flat_map(|(_, render)| bytes(&render()))
            .collect()
    };
    if let Some(path) = std::env::var_os(OUTPUT) {
        return std::fs::write(path, everything());
    }
    let child = |name: &str| -> std::io::Result<Vec<u8>> {
        let path = std::env::temp_dir().join(format!("sholto-det-{}-{name}", std::process::id()));
        let status = std::process::Command::new(std::env::current_exe()?)
            .args(["two_processes_render_the_same_bytes", "--exact"])
            .env(OUTPUT, &path)
            .status()?;
        assert!(status.success(), "{name}: {status}");
        let written = std::fs::read(&path);
        std::fs::remove_file(&path)?;
        written
    };
    let (a, b) = (child("a")?, child("b")?);
    assert!(a.len() > 44, "suspiciously small");
    assert!(a == b);
    Ok(())
}
