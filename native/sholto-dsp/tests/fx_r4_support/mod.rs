//! Reads the reference vectors of one unit (docs/plans/rust-engine/frozen/vector-format.md).
#![allow(dead_code)] // Each test file uses its own part.

use std::fs;
use std::path::PathBuf;

use serde_json::Value;
use sholto_dsp::Effect;
use sholto_dsp::fx::stage::{OutputStage, SCRATCH_FRAMES};
use sholto_dsp::fx::{EffectKind, MIX_PARAM_ID, ParamCurve};

/// Level A.
pub const EXACT: f32 = 0.0;
/// Level C.
pub const CLOSE: f32 = 1e-4;

fn corpus() -> PathBuf {
    PathBuf::from(env!("CARGO_MANIFEST_DIR")).join("../../tests/golden-corpus")
}

fn json(path: PathBuf) -> Value {
    let text = fs::read_to_string(&path).unwrap_or_else(|e| panic!("{}: {e}", path.display()));
    serde_json::from_str(&text).unwrap_or_else(|e| panic!("{}: {e}", path.display()))
}

pub struct Unit {
    folder: PathBuf,
    cases: Vec<Value>,
}

/// `None`, saying so, only while the unit's folder is not there.
pub fn unit(name: &str) -> Option<Unit> {
    let folder = corpus().join("vectors").join(name);
    if !folder.exists() {
        eprintln!("vectors missing: {}", folder.display());
        return None;
    }
    let index = json(folder.join("index.json"));
    assert_eq!(index["format"], 1);
    assert_eq!(index["sampleRate"], 48_000);
    let cases = index["cases"].as_array().expect("cases").clone();
    assert!(!cases.is_empty(), "{name}: no cases");
    Some(Unit { folder, cases })
}

impl Unit {
    pub fn cases(&self) -> Vec<Case> {
        self.cases
            .iter()
            .map(|case| {
                let setup = case["setup"].clone();
                let input = self.floats(setup["input"].as_str().expect("input"));
                let output = case["output"]
                    .as_str()
                    .map_or_else(Vec::new, |file| self.floats(file));
                Case {
                    name: case["name"].as_str().expect("name").to_owned(),
                    channels: setup["channels"].as_u64().expect("channels") as usize,
                    steps: case["steps"].as_array().expect("steps").clone(),
                    setup,
                    input,
                    output,
                }
            })
            .collect()
    }

    fn floats(&self, file: &str) -> Vec<f32> {
        let path = self.folder.join(file);
        let bytes = fs::read(&path).unwrap_or_else(|e| panic!("{}: {e}", path.display()));
        assert_eq!(bytes.len() % 4, 0, "{}", path.display());
        bytes
            .chunks_exact(4)
            .map(|b| f32::from_le_bytes([b[0], b[1], b[2], b[3]]))
            .collect()
    }
}

pub struct Case {
    pub name: String,
    pub channels: usize,
    pub setup: Value,
    pub steps: Vec<Value>,
    input: Vec<f32>,
    output: Vec<f32>,
}

impl Case {
    /// The buffer a `process` step starts with.
    pub fn buffer(&self, step: &Value) -> Vec<f32> {
        let offset = index(&step["inputOffset"]);
        let count = index(&step["frames"]) * self.channels;
        self.input[offset..offset + count].to_vec()
    }

    /// Fails at the first sample further than `tolerance` from the step's `out` slice.
    pub fn check(&self, step_number: usize, step: &Value, buf: &[f32], tolerance: f32) {
        let offset = index(&step["out"]["offset"]);
        let count = index(&step["out"]["count"]);
        assert_eq!(buf.len(), count, "{}: step {step_number}", self.name);
        let expected = &self.output[offset..offset + count];
        for (i, (&got, &want)) in buf.iter().zip(expected).enumerate() {
            let same = if want.is_nan() {
                got.is_nan()
            } else if tolerance == EXACT {
                got.to_bits() == want.to_bits()
            } else {
                got == want || (got - want).abs() <= tolerance
            };
            assert!(
                same,
                "{}: step {step_number}, sample {i}: got {got:e}, expected {want:e}",
                self.name
            );
        }
    }
}

pub fn index(value: &Value) -> usize {
    value.as_u64().expect("a count") as usize
}

/// A number as the index writes it: not-a-number and the infinities are strings.
pub fn number(value: &Value) -> f64 {
    match value.as_str() {
        Some("NaN") => f64::NAN,
        Some("Infinity") => f64::INFINITY,
        Some("-Infinity") => f64::NEG_INFINITY,
        Some(other) => panic!("not a number: {other}"),
        None => value.as_f64().expect("a number"),
    }
}

/// Runs one effect case: the output stage around `effect`. `set` is the effect's control half handing its settings on;
/// `tolerance` sees every `set_param` and says how close the samples from there on must be.
pub fn run_effect<E: Effect>(
    case: &Case,
    effect: &mut E,
    mut set: impl FnMut(&mut E, u32, f64),
    mut tolerance: impl FnMut(u32, f64) -> f32,
    start_tolerance: f32,
) {
    let mut stage = OutputStage::new(
        48_000,
        case.channels,
        vec![0.0; SCRATCH_FRAMES * case.channels],
    )
    .expect("stage");
    let mut allowed = start_tolerance;
    let mut processed = 0;
    for (n, step) in case.steps.iter().enumerate() {
        match step["op"].as_str().expect("op") {
            "set_param" => {
                let id = index(&step["id"]) as u32;
                let value = number(&step["value"]);
                if id == MIX_PARAM_ID {
                    stage.set_mix(value);
                } else {
                    set(effect, id, value);
                    allowed = tolerance(id, value).max(allowed);
                }
            }
            "reset" => stage.request_reset(),
            "process" => {
                let mut buf = case.buffer(step);
                stage.process(&mut buf, case.channels, effect);
                case.check(n, step, &buf, allowed);
                processed += 1;
            }
            other => panic!("{}: unknown op {other}", case.name),
        }
    }
    assert!(processed > 0, "{}: nothing processed", case.name);
}

/// The effect's parameter table against the catalogue recorded from the C#.
pub fn check_catalogue(kind: EffectKind) {
    let catalogue = json(corpus().join("effect-catalog.json"));
    let effect = catalogue["effects"]
        .as_array()
        .expect("effects")
        .iter()
        .find(|e| e["id"] == kind.id())
        .unwrap_or_else(|| panic!("{} is not in the catalogue", kind.id()));
    let rows = effect["params"].as_array().expect("params");
    assert_eq!(rows.len(), kind.params().len(), "{}", kind.id());
    for (row, param) in rows.iter().zip(kind.params()) {
        let curve = match param.curve {
            ParamCurve::Linear => "Linear",
            ParamCurve::Logarithmic => "Logarithmic",
            ParamCurve::Boolean => "Boolean",
        };
        assert_eq!(row["id"], param.id);
        assert_eq!(row["name"], param.name);
        assert_eq!(number(&row["min"]), param.min);
        assert_eq!(number(&row["max"]), param.max);
        assert_eq!(number(&row["default"]), param.default);
        assert_eq!(row["curve"], curve);
    }
}
