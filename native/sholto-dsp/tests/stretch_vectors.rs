//! Key lock against the reference vectors recorded from the C# class. Level A: bit for bit.

use std::fs;
use std::path::{Path, PathBuf};

use serde_json::Value;
use sholto_dsp::grain::{StemGrainSource, StemMix, StereoGrainSource};
use sholto_dsp::stretch::{KeyLockParams, KeyLockStretcher};
use sholto_dsp::{GrainSource, Stretcher};

fn folder() -> PathBuf {
    Path::new(env!("CARGO_MANIFEST_DIR")).join("../../tests/golden-corpus/vectors/key-lock")
}

/// serde_json's default float parser can be one bit out, which matters for the playhead. Quote the playheads so that
/// `str::parse`, which rounds correctly, reads them.
fn quote_playheads(mut text: String) -> String {
    for key in ["\"position\":", "\"positionAfter\":"] {
        let mut parts = text.split(key);
        let mut quoted = parts.next().unwrap_or_default().to_owned();
        for part in parts {
            let value = part.trim_start();
            let end = value.find([',', '}', '\n', '\r']).unwrap_or(value.len());
            let (number, rest) = value.split_at(end);
            quoted.push_str(key);
            quoted.push('"');
            quoted.push_str(number.trim().trim_matches('"'));
            quoted.push('"');
            quoted.push_str(rest);
        }
        text = quoted;
    }
    text
}

fn number(value: &Value) -> f64 {
    match value {
        Value::String(text) => text.parse().unwrap(),
        other => other.as_f64().unwrap(),
    }
}

fn count(value: &Value) -> usize {
    value.as_u64().unwrap() as usize
}

fn floats(path: &Path) -> Vec<f32> {
    let bytes = fs::read(path).unwrap_or_else(|e| panic!("{}: {e}", path.display()));
    bytes
        .chunks_exact(4)
        .map(|b| f32::from_le_bytes([b[0], b[1], b[2], b[3]]))
        .collect()
}

fn same(a: f32, b: f32) -> bool {
    a.to_bits() == b.to_bits() || (a.is_nan() && b.is_nan())
}

fn run(case: &Value, src: &mut dyn GrainSource, output: &[f32]) {
    let name = case["name"].as_str().unwrap();
    let setup = &case["setup"];
    let params = KeyLockParams {
        window_frames: count(&setup["windowFrames"]),
        search_frames: count(&setup["searchFrames"]),
        correlation_decimation: count(&setup["correlationDecimation"]),
        ..KeyLockParams::default()
    };
    let memory = vec![0.0_f32; KeyLockStretcher::<Vec<f32>>::memory_len(&params)];
    let mut stretcher = KeyLockStretcher::new(&params, memory).unwrap();

    for (index, step) in case["steps"].as_array().unwrap().iter().enumerate() {
        match step["op"].as_str().unwrap() {
            "reset" => stretcher.reset(),
            "render" => {
                let mut out = vec![0.0_f32; 2 * count(&step["frames"])];
                let mut position = number(&step["position"]);
                let written = stretcher.render(
                    src,
                    &mut out,
                    &mut position,
                    number(&step["startSpeed"]) as f32,
                    number(&step["endSpeed"]) as f32,
                );

                let slice = &step["out"];
                let offset = count(&slice["offset"]);
                let expected = &output[offset..offset + count(&slice["count"])];
                assert_eq!(out.len(), expected.len(), "{name} step {index}");
                if let Some(i) = (0..out.len()).find(|&i| !same(out[i], expected[i])) {
                    panic!(
                        "{name} step {index}: first difference at sample {i}: {:e} for {:e}",
                        out[i], expected[i]
                    );
                }
                assert_eq!(written, count(&step["written"]), "{name} step {index}");
                let after = number(&step["positionAfter"]);
                assert!(
                    position.to_bits() == after.to_bits() || (position.is_nan() && after.is_nan()),
                    "{name} step {index}: playhead {position} for {after}"
                );
            }
            other => panic!("{name}: unknown op {other}"),
        }
    }
}

#[test]
fn key_lock_matches_the_csharp_vectors() {
    let folder = folder();
    if !folder.exists() {
        eprintln!("vectors missing: {}", folder.display());
        return;
    }
    let text = fs::read_to_string(folder.join("index.json")).unwrap();
    let index: Value = serde_json::from_str(&quote_playheads(text)).unwrap();
    assert_eq!(index["format"], 1);
    assert_eq!(index["unit"], "key-lock");
    let cases = index["cases"].as_array().unwrap();
    assert!(!cases.is_empty());

    for case in cases {
        let setup = &case["setup"];
        let length = count(&setup["length"]);
        let output = case["output"]
            .as_str()
            .map(|file| floats(&folder.join(file)))
            .unwrap_or_default();
        let load = |file: &Value| {
            let mut samples = floats(&folder.join(file.as_str().unwrap()));
            samples.truncate(length);
            samples
        };

        match setup["sourceKind"].as_str().unwrap() {
            "stereo" => {
                let samples = load(&setup["source"]);
                run(case, &mut StereoGrainSource::new(&samples), &output);
            }
            "stem" => {
                let stems: Vec<Vec<f32>> = setup["stems"]
                    .as_array()
                    .unwrap()
                    .iter()
                    .map(load)
                    .collect();
                let mut source = StemGrainSource::new([&stems[0], &stems[1], &stems[2], &stems[3]]);
                let mix = &setup["mix"];
                source.set_mix(StemMix {
                    gains: std::array::from_fn(|i| number(&mix["gains"][i]) as f32),
                    looping: mix["looping"].as_bool().unwrap(),
                    loop_start_frame: mix["loopStartFrame"].as_i64().unwrap(),
                    loop_end_frame: mix["loopEndFrame"].as_i64().unwrap(),
                    fade_frames: mix["fadeFrames"].as_i64().unwrap(),
                });
                run(case, &mut source, &output);
            }
            other => panic!("unknown source kind {other}"),
        }
    }
}
