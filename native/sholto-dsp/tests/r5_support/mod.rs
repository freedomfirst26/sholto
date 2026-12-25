//! Shared by the echo, roll, crush and trans tests: runs a unit's reference vectors against a whole effect (output
//! stage and sound half), and checks its parameter table against the catalogue. Formats:
//! docs/plans/rust-engine/frozen/vector-format.md.

use std::fs;
use std::path::PathBuf;

use serde_json::Value;
use sholto_dsp::fx::stage::OutputStage;
use sholto_dsp::fx::{EffectParam, MIX_PARAM_ID, ParamCurve};

pub const RATE: u32 = 48_000;

/// One effect as the vectors drive it: the control half, the sound half and the output stage.
pub trait Rig {
    fn set_param(&mut self, id: u32, value: f64);
    fn reset(&mut self);
    fn process(&mut self, buf: &mut [f32], channels: usize);

    fn set_tempo(&mut self, bpm: f64) {
        panic!("this effect has no tempo: {bpm}");
    }

    fn set_grid(&mut self, anchor_sec: Option<f64>, beat_period_sec: f64) {
        panic!("this effect has no grid: {anchor_sec:?} {beat_period_sec}");
    }

    fn set_clock(&mut self, position_frames: i64, speed: f32) {
        panic!("this effect has no clock: {position_frames} {speed}");
    }
}

pub fn stage(channels: usize) -> OutputStage<Vec<f32>> {
    OutputStage::new(
        RATE,
        channels,
        vec![0.0; OutputStage::<Vec<f32>>::scratch_len(channels)],
    )
    .unwrap()
}

/// True when the order was Mix, which belongs to the stage.
pub fn set_mix(stage: &mut OutputStage<Vec<f32>>, id: u32, value: f64) -> bool {
    if id == MIX_PARAM_ID {
        stage.set_mix(value);
    }
    id == MIX_PARAM_ID
}

fn corpus() -> PathBuf {
    PathBuf::from(env!("CARGO_MANIFEST_DIR")).join("../../tests/golden-corpus")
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

fn index_of(value: &Value) -> usize {
    usize::try_from(value.as_u64().unwrap()).unwrap()
}

fn floats(path: PathBuf) -> Vec<f32> {
    let bytes = fs::read(&path).unwrap_or_else(|e| panic!("{}: {e}", path.display()));
    assert_eq!(bytes.len() % 4, 0, "{}", path.display());
    bytes
        .chunks_exact(4)
        .map(|b| f32::from_le_bytes([b[0], b[1], b[2], b[3]]))
        .collect()
}

/// `tolerance` `None` is bit-identical (level A). While the unit's folder is missing this only says so.
pub fn run_vectors(unit: &str, tolerance: Option<f32>, build: impl Fn(&Value) -> Box<dyn Rig>) {
    let dir = corpus().join("vectors").join(unit);
    if !dir.is_dir() {
        println!("vectors missing: {} (nothing compared)", dir.display());
        return;
    }
    let text = fs::read_to_string(dir.join("index.json")).unwrap();
    let index: Value = serde_json::from_str(&text).unwrap();
    assert_eq!(index["format"], 1);
    assert_eq!(index["unit"], unit);
    assert_eq!(index["sampleRate"], RATE);
    let cases = index["cases"].as_array().unwrap();
    assert!(!cases.is_empty(), "{unit} has no cases");

    for case in cases {
        let name = case["name"].as_str().unwrap();
        let setup = &case["setup"];
        let channels = index_of(&setup["channels"]);
        let input = floats(dir.join(setup["input"].as_str().unwrap()));
        let output = case["output"].as_str().map(|f| floats(dir.join(f)));
        let mut rig = build(setup);

        for (at, step) in case["steps"].as_array().unwrap().iter().enumerate() {
            match step["op"].as_str().unwrap() {
                "set_param" => {
                    let id = u32::try_from(index_of(&step["id"])).unwrap();
                    rig.set_param(id, number(&step["value"]));
                }
                "set_tempo" => rig.set_tempo(number(&step["bpm"])),
                "set_grid" => {
                    let anchor = &step["anchorSec"];
                    let anchor = (!anchor.is_null()).then(|| number(anchor));
                    rig.set_grid(anchor, number(&step["beatPeriodSec"]));
                }
                "set_clock" => rig.set_clock(
                    step["positionFrames"].as_i64().unwrap(),
                    number(&step["speed"]) as f32,
                ),
                "reset" => rig.reset(),
                "process" => {
                    let count = index_of(&step["frames"]) * channels;
                    let from = index_of(&step["inputOffset"]);
                    let mut buf = input[from..from + count].to_vec();
                    rig.process(&mut buf, channels);

                    let out = &step["out"];
                    let offset = index_of(&out["offset"]);
                    assert_eq!(index_of(&out["count"]), count);
                    let want = &output.as_ref().unwrap()[offset..offset + count];
                    for (i, (&got, &want)) in buf.iter().zip(want).enumerate() {
                        let same = if want.is_nan() {
                            got.is_nan()
                        } else {
                            match tolerance {
                                None => got.to_bits() == want.to_bits(),
                                Some(t) => got == want || (got - want).abs() <= t,
                            }
                        };
                        assert!(
                            same,
                            "{unit}/{name} step {at} sample {i}: got {got:e}, C# gave {want:e}"
                        );
                    }
                }
                other => panic!("{unit}/{name}: unknown op {other}"),
            }
        }
    }
}

/// The table must be the one the C# effect publishes.
pub fn check_catalog(id: &str, params: &[EffectParam]) {
    let text = fs::read_to_string(corpus().join("effect-catalog.json")).unwrap();
    let catalog: Value = serde_json::from_str(&text).unwrap();
    let effect = catalog["effects"]
        .as_array()
        .unwrap()
        .iter()
        .find(|e| e["id"] == id)
        .unwrap_or_else(|| panic!("{id} is not in the catalogue"));
    let rows = effect["params"].as_array().unwrap();
    assert_eq!(rows.len(), params.len());
    for (row, param) in rows.iter().zip(params) {
        assert_eq!(row["id"], param.id);
        assert_eq!(row["name"], param.name);
        assert_eq!(number(&row["min"]), param.min);
        assert_eq!(number(&row["max"]), param.max);
        assert_eq!(number(&row["default"]), param.default);
        let curve = match param.curve {
            ParamCurve::Linear => "Linear",
            ParamCurve::Logarithmic => "Logarithmic",
            ParamCurve::Boolean => "Boolean",
        };
        assert_eq!(row["curve"], curve);
    }
}
