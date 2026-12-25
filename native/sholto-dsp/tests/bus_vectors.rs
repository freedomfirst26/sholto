//! The C# engine's recorded output for the limiter and the router, bit for bit
//! (docs/plans/rust-engine/frozen/vector-format.md).
//!
//! The router's loop over the decks belongs to the engine. `Router` below is that loop as `CueOutputRouter.Render` has
//! it, so the pieces in `bus` can be held to the whole router's output.

use std::fs;
use std::path::PathBuf;

use serde_json::Value;
use sholto_dsp::bus::limiter::{LimiterParams, PeakLimiter};
use sholto_dsp::bus::meter::max_abs;
use sholto_dsp::bus::mix::{BusGains, HeadphoneMix, bus_gains, mix_deck_into};
use sholto_dsp::fx::smooth::db_to_gain;

const SAMPLE_RATE: u32 = 48_000;

fn unit_folder(unit: &str) -> Option<PathBuf> {
    let folder = PathBuf::from(env!("CARGO_MANIFEST_DIR"))
        .join("../../tests/golden-corpus/vectors")
        .join(unit);
    if folder.is_dir() {
        return Some(folder);
    }
    println!("vectors missing: {}", folder.display());
    None
}

fn cases(folder: &std::path::Path) -> Vec<Value> {
    let text = fs::read_to_string(folder.join("index.json")).unwrap();
    let index: Value = serde_json::from_str(&text).unwrap();
    assert_eq!(index["format"], 1);
    let cases = index["cases"].as_array().unwrap().clone();
    assert!(!cases.is_empty(), "no cases in {}", folder.display());
    cases
}

fn floats(folder: &std::path::Path, file: &Value) -> Vec<f32> {
    let bytes = fs::read(folder.join(file.as_str().unwrap())).unwrap();
    bytes
        .chunks_exact(4)
        .map(|b| f32::from_le_bytes([b[0], b[1], b[2], b[3]]))
        .collect()
}

fn number(value: &Value) -> f64 {
    match value.as_str() {
        Some("NaN") => f64::NAN,
        Some("Infinity") => f64::INFINITY,
        Some("-Infinity") => f64::NEG_INFINITY,
        Some(other) => panic!("not a number: {other}"),
        None => value.as_f64().unwrap(),
    }
}

fn count(value: &Value) -> usize {
    usize::try_from(value.as_u64().unwrap()).unwrap()
}

fn same(a: f32, b: f32) -> bool {
    a.to_bits() == b.to_bits() || (a.is_nan() && b.is_nan())
}

fn assert_slice(actual: &[f32], output: &[f32], slice: &Value, what: &str) {
    let offset = count(&slice["offset"]);
    let expected = &output[offset..offset + count(&slice["count"])];
    assert_eq!(actual.len(), expected.len(), "{what}: length");
    if let Some(i) = (0..actual.len()).find(|&i| !same(actual[i], expected[i])) {
        panic!(
            "{what}: sample {i} is {:e}, C# gave {:e}",
            actual[i], expected[i]
        );
    }
}

type Limiter = PeakLimiter<Vec<f32>, Vec<i64>>;

fn limiter(params: &LimiterParams) -> Limiter {
    // Dirty memory: `new` has to clear it.
    let floats = vec![7.0; Limiter::floats_len(SAMPLE_RATE, params)];
    let frames = vec![7; Limiter::frames_len(SAMPLE_RATE, params)];
    PeakLimiter::new(SAMPLE_RATE, params, floats, frames).unwrap()
}

#[test]
fn limiter_matches_the_recorded_output() {
    let Some(folder) = unit_folder("limiter") else {
        return;
    };
    for case in cases(&folder) {
        let name = case["name"].as_str().unwrap();
        let setup = &case["setup"];
        let params = LimiterParams {
            ceiling_db: number(&setup["ceilingDb"]),
            lookahead_ms: number(&setup["lookaheadMs"]),
            release_ms: number(&setup["releaseMs"]),
        };
        let (channels, offset) = (count(&setup["channels"]), count(&setup["offset"]));
        let input = floats(&folder, &setup["input"]);
        let output = floats(&folder, &case["output"]);
        let mut limiter = limiter(&params);
        assert_eq!(limiter.latency_frames(), count(&setup["latencyFrames"]));
        assert!(same(limiter.ceiling(), number(&setup["ceiling"]) as f32));

        for (s, step) in case["steps"].as_array().unwrap().iter().enumerate() {
            assert_eq!(step["op"], "process");
            let start = count(&step["inputOffset"]);
            let mut buf = input[start..start + count(&step["frames"]) * channels].to_vec();
            limiter.process(&mut buf, channels, offset);
            assert_slice(&buf, &output, &step["out"], &format!("{name} step {s}"));
        }
    }
}

#[test]
fn deck_mixing_matches_the_recorded_output() {
    let Some(folder) = unit_folder("router-mix") else {
        return;
    };
    for case in cases(&folder) {
        let name = case["name"].as_str().unwrap();
        let dest = floats(&folder, &case["setup"]["dest"]);
        let stereo = floats(&folder, &case["setup"]["stereo"]);
        let output = floats(&folder, &case["output"]);
        for (s, step) in case["steps"].as_array().unwrap().iter().enumerate() {
            assert_eq!(step["op"], "mix");
            let (channels, frames) = (count(&step["channels"]), count(&step["frames"]));
            let gains = BusGains {
                master: number(&step["masterGain"]) as f32,
                cue: number(&step["cueGain"]) as f32,
            };
            let mut buf = dest[..frames * channels].to_vec();
            mix_deck_into(&mut buf, &stereo[..frames * 2], frames, channels, gains);
            assert_slice(&buf, &output, &step["out"], &format!("{name} step {s}"));
        }
    }
}

struct Deck {
    signal: Vec<f32>,
    master_gain: f32,
    cue_active: bool,
}

struct Router {
    channels: usize,
    decks: Vec<Deck>,
    headroom: f32,
    master_limiter: Limiter,
    cue_limiter: Limiter,
    master_cue: bool,
    knob: Option<HeadphoneMix>,
}

impl Router {
    /// Returns the device buffer and the post-fader peak each deck was told.
    fn render(&mut self, frames: usize, input_offset: usize) -> (Vec<f32>, Vec<Option<f32>>) {
        let mut buf = vec![0.0; frames * self.channels];
        let mut peaks = Vec::new();
        for deck in &self.decks {
            // Past the end of its signal a deck is silent.
            let stereo: Vec<f32> = (input_offset..input_offset + frames * 2)
                .map(|i| deck.signal.get(i).copied().unwrap_or(0.0))
                .collect();
            let gains = bus_gains(
                deck.cue_active,
                deck.master_gain,
                self.master_cue,
                self.knob,
            );
            let mg = gains.master;
            peaks.push((mg > 0.0).then(|| max_abs(&stereo) * mg * self.headroom));
            if mg == 0.0 && gains.cue == 0.0 {
                continue;
            }
            let scaled = BusGains {
                master: mg * self.headroom,
                cue: gains.cue * self.headroom,
            };
            mix_deck_into(&mut buf, &stereo, frames, self.channels, scaled);
        }
        self.master_limiter.process(&mut buf, self.channels, 0);
        if self.channels >= 4 {
            self.cue_limiter.process(&mut buf, self.channels, 2);
        }
        (buf, peaks)
    }
}

#[test]
fn router_matches_the_recorded_output() {
    let Some(folder) = unit_folder("router") else {
        return;
    };
    for case in cases(&folder) {
        let name = case["name"].as_str().unwrap();
        let setup = &case["setup"];
        let params = LimiterParams {
            ceiling_db: number(&setup["limiterCeilingDb"]),
            lookahead_ms: number(&setup["limiterLookaheadMs"]),
            release_ms: number(&setup["limiterReleaseMs"]),
        };
        let mut router = Router {
            channels: count(&setup["channels"]),
            decks: setup["decks"]
                .as_array()
                .unwrap()
                .iter()
                .map(|file| Deck {
                    signal: floats(&folder, file),
                    master_gain: 0.0,
                    cue_active: false,
                })
                .collect(),
            headroom: db_to_gain(number(&setup["headroomDb"])) as f32,
            master_limiter: limiter(&params),
            cue_limiter: limiter(&params),
            master_cue: setup["masterCue"].as_bool().unwrap(),
            knob: None,
        };
        let output = floats(&folder, &case["output"]);

        for (s, step) in case["steps"].as_array().unwrap().iter().enumerate() {
            let what = format!("{name} step {s}");
            match step["op"].as_str().unwrap() {
                "set_deck" => {
                    let deck = &mut router.decks[count(&step["deck"])];
                    deck.master_gain = number(&step["masterGain"]) as f32;
                    deck.cue_active = step["cueActive"].as_bool().unwrap();
                }
                "set_master_cue" => router.master_cue = step["on"].as_bool().unwrap(),
                "set_headphone_mix" => {
                    router.knob = (!step["cue"].is_null()).then(|| {
                        HeadphoneMix::new(
                            number(&step["cue"]) as f32,
                            number(&step["master"]) as f32,
                        )
                    });
                }
                "render" => {
                    let (buf, peaks) =
                        router.render(count(&step["frames"]), count(&step["inputOffset"]));
                    assert_slice(&buf, &output, &step["out"], &what);
                    let expected = step["peaks"].as_array().unwrap();
                    assert_eq!(peaks.len(), expected.len(), "{what}: decks");
                    for (peak, wanted) in peaks.iter().zip(expected) {
                        match peak {
                            None => assert!(wanted.is_null(), "{what}: no peak, C# gave {wanted}"),
                            Some(peak) => assert!(
                                !wanted.is_null() && same(*peak, number(wanted) as f32),
                                "{what}: peak {peak:e}, C# gave {wanted}"
                            ),
                        }
                    }
                }
                other => panic!("{what}: unknown op {other}"),
            }
        }
    }
}
