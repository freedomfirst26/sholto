//! The C# providers' recorded output (docs/plans/rust-engine/frozen/vector-format.md, units `scratch-provider`,
//! `stem-provider` and `handover`), bit for bit.

mod source_support;

use std::path::{Path, PathBuf};

use serde_json::Value;
use sholto_dsp::source::{LoopBounds, SourceParams};
use source_support::*;

fn folder(unit: &str) -> PathBuf {
    Path::new(env!("CARGO_MANIFEST_DIR"))
        .join("../../tests/golden-corpus/vectors")
        .join(unit)
}

fn floats(path: &Path) -> Vec<f32> {
    std::fs::read(path)
        .unwrap_or_else(|e| panic!("{}: {e}", path.display()))
        .chunks_exact(4)
        .map(|b| f32::from_le_bytes([b[0], b[1], b[2], b[3]]))
        .collect()
}

fn number(value: &Value) -> f64 {
    match value.as_str() {
        Some("NaN") => f64::NAN,
        Some("Infinity") => f64::INFINITY,
        Some("-Infinity") => f64::NEG_INFINITY,
        _ => value
            .as_f64()
            .unwrap_or_else(|| panic!("not a number: {value}")),
    }
}

fn whole(value: &Value) -> i64 {
    value
        .as_i64()
        .unwrap_or_else(|| panic!("not a whole number: {value}"))
}

fn text(value: &Value) -> &str {
    value
        .as_str()
        .unwrap_or_else(|| panic!("not a string: {value}"))
}

/// The case's audio: what is on the deck before any handover, and the stems.
struct Case {
    track: Option<Vec<f32>>,
    stems: Option<Stems>,
}

impl Case {
    fn load(dir: &Path, setup: &Value) -> Self {
        let track = setup.get("source").map(|file| {
            let mut samples = floats(&dir.join(text(file)));
            samples.truncate(whole(&setup["length"]) as usize);
            samples
        });
        let stems = setup.get("stems").map(|files| {
            let length = whole(setup.get("stemLength").unwrap_or(&setup["length"])) as usize;
            Stems(std::array::from_fn(|i| {
                let mut samples = floats(&dir.join(text(&files[i])));
                samples.truncate(length);
                samples
            }))
        });
        Self { track, stems }
    }
}

fn params(setup: &Value) -> SourceParams {
    let mut params = SourceParams::default();
    if let Some(v) = setup.get("maxSpeed") {
        params.varispeed.max_speed = number(v);
    }
    if let Some(v) = setup.get("keyLockMinSpeed") {
        params.key_lock.min_speed = number(v);
    }
    if let Some(v) = setup.get("keyLockMaxSpeed") {
        params.key_lock.max_speed = number(v);
    }
    if let Some(v) = setup.get("loopFadeMs") {
        params.loop_fade_ms = number(v);
    }
    params
}

fn run(unit: &str) {
    let dir = folder(unit);
    if !dir.exists() {
        println!("vectors missing: {}", dir.display());
        return;
    }
    let index: Value =
        serde_json::from_slice(&std::fs::read(dir.join("index.json")).unwrap()).unwrap();
    assert_eq!(whole(&index["format"]), 1);
    let cases = index["cases"].as_array().unwrap();
    assert!(!cases.is_empty(), "{unit}: no cases");
    for case in cases {
        run_case(&dir, unit, case);
    }
}

fn run_case(dir: &Path, unit: &str, case: &Value) {
    let name = format!("{unit}/{}", text(&case["name"]));
    let setup = &case["setup"];
    let audio = Case::load(dir, setup);
    let expected = case
        .get("output")
        .map(|file| floats(&dir.join(text(file))))
        .unwrap_or_default();
    let mut rig = Rig::with(&params(setup));
    let mut on_stems = audio.track.is_none();
    let first = audio
        .track
        .as_ref()
        .map_or_else(|| audio.stems.as_ref().unwrap().samples(), Vec::len);
    rig.deck.load(first as u64);

    for (n, step) in case["steps"].as_array().unwrap().iter().enumerate() {
        let at = format!("{name} step {n}");
        match text(&step["op"]) {
            "set_speed" => rig.deck.set_speed(number(&step["speed"]) as f32),
            "set_key_lock" => rig.deck.set_key_lock(step["on"].as_bool().unwrap()),
            "set_gain" => rig
                .deck
                .set_stem_gain(whole(&step["stem"]) as usize, number(&step["gain"]) as f32),
            "set_loop" => rig
                .deck
                .set_loop(step["start"].as_i64().map(|start| LoopBounds {
                    start: start as u64,
                    end: whole(&step["end"]) as u64,
                })),
            "build_loop_tail" => rig.deck.build_loop_tail(
                audio.stems.as_ref().unwrap().slices(),
                whole(&step["loopEndSample"]) as u64,
            ),
            "seek" => {
                // The C# clamps a negative offset to the start; here there is none to pass.
                rig.deck.seek(whole(&step["offset"]).max(0) as u64);
                assert_eq!(rig.deck.position() as i64, whole(&step["position"]), "{at}");
            }
            "hand_over" => {
                let stems = audio.stems.as_ref().unwrap();
                if step["now"].as_bool().unwrap() {
                    rig.switch_now(stems);
                } else {
                    rig.deck.switch_to_stems(stems.samples() as u64);
                }
                on_stems = true;
                assert_eq!(rig.deck.position() as i64, whole(&step["position"]), "{at}");
            }
            "read" => {
                let frames = whole(&step["samples"]) as usize / 2;
                let (written, out) = if on_stems {
                    rig.stems(audio.stems.as_ref().unwrap(), frames)
                } else {
                    rig.track(audio.track.as_ref().unwrap(), frames)
                };
                assert_eq!(written as i64 * 2, whole(&step["returned"]), "{at}");
                assert_eq!(rig.deck.position() as i64, whole(&step["position"]), "{at}");
                if let Some(ended) = step.get("endOfStream") {
                    assert_eq!(written == 0, ended.as_bool().unwrap(), "{at}");
                }
                let from = whole(&step["out"]["offset"]) as usize;
                let count = whole(&step["out"]["count"]) as usize;
                assert_eq!(out.len(), count, "{at}");
                for (i, (&got, &want)) in out.iter().zip(&expected[from..from + count]).enumerate()
                {
                    assert!(
                        got.to_bits() == want.to_bits() || (got.is_nan() && want.is_nan()),
                        "{at} sample {i}: {got:?}, expected {want:?}"
                    );
                }
            }
            other => panic!("{at}: unknown op {other}"),
        }
    }
}

#[test]
fn scratch_provider() {
    run("scratch-provider");
}

#[test]
fn stem_provider() {
    run("stem-provider");
}

#[test]
fn handover() {
    run("handover");
}
