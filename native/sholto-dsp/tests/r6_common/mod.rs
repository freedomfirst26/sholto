//! Runs the reverb, flanger and filter sweep vectors (docs/plans/rust-engine/frozen/vector-format.md): the whole effect,
//! output stage and sound half, as C#'s `Process` does.

use std::path::PathBuf;

use serde_json::Value;
use sholto_dsp::Effect;
use sholto_dsp::fx::MIX_PARAM_ID;
use sholto_dsp::fx::stage::OutputStage;

pub const RATE: u32 = 48000;

/// A sound half with the control half that feeds it.
pub trait Rig {
    fn param(&mut self, id: u32, value: f64);
    fn tempo(&mut self, bpm: f64);
    /// The control half of a reset.
    fn switch_off(&mut self);
    fn sound(&mut self) -> &mut dyn Effect;
}

fn number(value: &Value) -> f64 {
    match value.as_str() {
        Some("NaN") => f64::NAN,
        Some("Infinity") => f64::INFINITY,
        Some("-Infinity") => f64::NEG_INFINITY,
        Some(other) => panic!("not a number: {other}"),
        None => value.as_f64().expect("a number"),
    }
}

fn count(value: &Value) -> usize {
    usize::try_from(value.as_u64().expect("a count")).expect("fits")
}

fn floats(path: &PathBuf) -> Vec<f32> {
    let bytes = std::fs::read(path).unwrap_or_else(|e| panic!("{}: {e}", path.display()));
    bytes
        .chunks_exact(4)
        .map(|b| f32::from_le_bytes([b[0], b[1], b[2], b[3]]))
        .collect()
}

/// The `pad` options of a case's setup.
pub fn pad(setup: &Value, key: &str) -> f64 {
    number(&setup["pad"][key])
}

/// `tolerance` of zero means bit-identical.
pub fn run(unit: &str, tolerance: f32, build: impl Fn(&Value, usize) -> Box<dyn Rig>) {
    let folder = PathBuf::from(env!("CARGO_MANIFEST_DIR"))
        .join("../../tests/golden-corpus/vectors")
        .join(unit);
    if !folder.exists() {
        eprintln!("vectors missing: {}", folder.display());
        return;
    }
    let index = std::fs::read_to_string(folder.join("index.json")).expect("index.json");
    let index: Value = serde_json::from_str(&index).expect("json");
    assert_eq!(index["format"], 1);
    assert_eq!(index["sampleRate"], RATE);
    let cases = index["cases"].as_array().expect("cases");
    assert!(!cases.is_empty());

    for case in cases {
        let name = case["name"].as_str().expect("name");
        let setup = &case["setup"];
        let channels = count(&setup["channels"]);
        let input = floats(&folder.join(setup["input"].as_str().expect("input")));
        let expected = case["output"]
            .as_str()
            .map(|file| floats(&folder.join(file)))
            .unwrap_or_default();
        let mut rig = build(setup, channels);
        let scratch = vec![0.0; OutputStage::<Vec<f32>>::scratch_len(channels)];
        let mut stage = OutputStage::new(RATE, channels, scratch).expect("stage");

        for (at, step) in case["steps"].as_array().expect("steps").iter().enumerate() {
            match step["op"].as_str().expect("op") {
                "set_param" => {
                    let id = u32::try_from(count(&step["id"])).expect("id");
                    let value = number(&step["value"]);
                    if id == MIX_PARAM_ID {
                        stage.set_mix(value);
                    } else {
                        rig.param(id, value);
                    }
                }
                "set_tempo" => rig.tempo(number(&step["bpm"])),
                "reset" => {
                    rig.switch_off();
                    stage.request_reset();
                }
                "process" => {
                    let len = count(&step["frames"]) * channels;
                    let from = count(&step["inputOffset"]);
                    let mut buf = input[from..from + len].to_vec();
                    stage.process(&mut buf, channels, rig.sound());
                    let offset = count(&step["out"]["offset"]);
                    assert_eq!(count(&step["out"]["count"]), len);
                    let want = &expected[offset..offset + len];
                    for (i, (&got, &want)) in buf.iter().zip(want).enumerate() {
                        let same = if want.is_nan() {
                            got.is_nan()
                        } else if tolerance == 0.0 {
                            got.to_bits() == want.to_bits()
                        } else {
                            (got - want).abs() <= tolerance
                        };
                        assert!(
                            same,
                            "{unit}/{name}, step {at}, sample {i}: got {got:?}, C# had {want:?}"
                        );
                    }
                }
                other => panic!("{unit}/{name}: unknown op {other}"),
            }
        }
    }
}

/// An effect's parameter table is the one the C# catalogue exports.
pub fn check_catalog(id: &str, params: &[sholto_dsp::fx::EffectParam]) {
    let path = PathBuf::from(env!("CARGO_MANIFEST_DIR"))
        .join("../../tests/golden-corpus/effect-catalog.json");
    let text = std::fs::read_to_string(path).expect("effect-catalog.json");
    let catalog: Value = serde_json::from_str(&text).expect("json");
    let effect = catalog["effects"]
        .as_array()
        .expect("effects")
        .iter()
        .find(|effect| effect["id"] == id)
        .expect("the effect is in the catalogue");
    let rows = effect["params"].as_array().expect("params");
    assert_eq!(rows.len(), params.len());
    for (row, param) in rows.iter().zip(params) {
        assert_eq!(count(&row["id"]), param.id as usize);
        assert_eq!(row["name"], param.name);
        assert_eq!(number(&row["min"]), param.min);
        assert_eq!(number(&row["max"]), param.max);
        assert_eq!(number(&row["default"]), param.default);
        assert_eq!(row["curve"], format!("{:?}", param.curve));
    }
}
