//! Reading unit vectors (docs/plans/rust-engine/frozen/vector-format.md) for the resample and grain tests.
//! Exact f64 values need serde_json's `float_roundtrip` feature.
#![allow(dead_code)] // Each test file uses its own part.

use std::path::PathBuf;

use serde_json::Value;

pub struct Unit {
    folder: PathBuf,
    pub cases: Vec<Value>,
}

/// The unit's vectors, or `None` (with a message) while its folder is missing.
pub fn unit(name: &str) -> Option<Unit> {
    let folder = PathBuf::from(env!("CARGO_MANIFEST_DIR"))
        .join("../../tests/golden-corpus/vectors")
        .join(name);
    if !folder.is_dir() {
        eprintln!("vectors missing: {}", folder.display());
        return None;
    }
    let text = std::fs::read_to_string(folder.join("index.json")).expect("index.json");
    let index: Value = serde_json::from_str(&text).expect("index.json parses");
    assert_eq!(int(&index["format"]), 1, "vector format");
    let cases = index["cases"].as_array().expect("cases").clone();
    assert!(!cases.is_empty(), "{name}: no cases");
    Some(Unit { folder, cases })
}

impl Unit {
    pub fn floats(&self, file: &Value) -> Vec<f32> {
        let path = self.folder.join(file.as_str().expect("file name"));
        let bytes = std::fs::read(&path).expect("vector file");
        bytes
            .chunks_exact(4)
            .map(|b| f32::from_le_bytes([b[0], b[1], b[2], b[3]]))
            .collect()
    }
}

/// A number, or "NaN", "Infinity", "-Infinity".
pub fn number(value: &Value) -> f64 {
    match value.as_str() {
        Some(text) => text.parse().expect("number"),
        None => value.as_f64().expect("number"),
    }
}

pub fn int(value: &Value) -> i64 {
    value.as_i64().expect("integer")
}

pub fn size(value: &Value) -> usize {
    usize::try_from(int(value)).expect("size")
}

/// Bit for bit, except that any not-a-number matches any other.
pub fn assert_same(actual: &[f32], output: &[f32], slice: &Value, what: &str) {
    let offset = size(&slice["offset"]);
    let expected = &output[offset..offset + size(&slice["count"])];
    assert_eq!(actual.len(), expected.len(), "{what}: length");
    for (i, (a, e)) in actual.iter().zip(expected).enumerate() {
        assert!(
            a.to_bits() == e.to_bits() || (a.is_nan() && e.is_nan()),
            "{what}: first difference at sample {i}: {a:e} ({:08X}), expected {e:e} ({:08X})",
            a.to_bits(),
            e.to_bits()
        );
    }
}

/// A repeatable stereo test signal of `frames` frames, in -0.5..0.5.
pub fn noise(frames: usize, seed: u32) -> Vec<f32> {
    let mut state = seed.wrapping_mul(2_654_435_761) | 1;
    (0..frames * 2)
        .map(|_| {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            (state >> 8) as f32 / (1_u32 << 24) as f32 - 0.5
        })
        .collect()
}
