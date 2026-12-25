//! The generators of `docs/plans/rust-engine/frozen/script-format.md`: integer and IEEE basic operations only, so the
//! C# player makes the same bits. All sources are interleaved stereo.

use std::sync::Arc;

use serde_json::Value;

pub const SAMPLE_RATE: u64 = 48_000;

/// The longest source accepted: ten minutes.
const MAX_FRAMES: u64 = SAMPLE_RATE * 600;

pub enum Source {
    Track(Arc<Vec<f32>>),
    /// Drums, vocals, bass, other.
    Stems(Box<[Arc<Vec<f32>>; 4]>),
}

struct Noise(u32);

impl Noise {
    fn new(seed: u64) -> Self {
        let state = (seed as u32).wrapping_mul(2_654_435_761).wrapping_add(1);
        Self(if state == 0 { 1 } else { state })
    }

    fn next(&mut self) -> f32 {
        let mut s = self.0;
        s ^= s << 13;
        s ^= s >> 17;
        s ^= s << 5;
        self.0 = s;
        ((s >> 8) as i32 - 8_388_608) as f32 / 8_388_608.0
    }
}

/// `(hz, amp)`.
pub type Partial = (u64, f32);

pub fn tones(seed: u64, frames: usize, partials: &[Partial], noise: f32) -> Vec<f32> {
    let increments: Vec<(u32, f32)> = partials
        .iter()
        .map(|&(hz, amp)| (((hz << 32) / SAMPLE_RATE) as u32, amp))
        .collect();
    let mut generator = Noise::new(seed);
    let mut out = Vec::with_capacity(frames * 2);
    for n in 0..frames {
        for off in [0_u32, 0x2000_0000] {
            let mut acc = 0.0_f32;
            for &(inc, amp) in &increments {
                let phase = (n as u32).wrapping_mul(inc).wrapping_add(off);
                let p = phase >> 8;
                let t = if p < 0x80_0000 { p } else { 0x100_0000 - p };
                let tri = (t as i32 - 0x40_0000) as f32 / 4_194_304.0;
                acc += tri * amp;
            }
            out.push(acc + generator.next() * noise);
        }
    }
    out
}

pub fn noise(seed: u64, frames: usize, amp: f32) -> Vec<f32> {
    let mut generator = Noise::new(seed);
    (0..frames * 2).map(|_| generator.next() * amp).collect()
}

pub fn clicks(bpm: f64, frames: usize, amp: f32) -> Vec<f32> {
    let period = ((2_880_000.0 / bpm + 0.5).floor() as u64).max(1);
    (0..frames as u64)
        .flat_map(|n| {
            let k = n % period;
            let value = if k < 96 {
                let sign: f32 = if (k / 24).is_multiple_of(2) {
                    1.0
                } else {
                    -1.0
                };
                (amp * ((96 - k) as f32 / 96.0)) * sign
            } else {
                0.0
            };
            [value, value]
        })
        .collect()
}

fn whole(source: &Value, field: &str) -> Result<u64, String> {
    source[field]
        .as_u64()
        .ok_or_else(|| format!("source without a whole number `{field}`"))
}

fn real(source: &Value, field: &str) -> Result<f64, String> {
    source[field]
        .as_f64()
        .ok_or_else(|| format!("source without a number `{field}`"))
}

/// One generator that makes a track.
fn track(source: &Value) -> Result<Vec<f32>, String> {
    let frames = whole(source, "frames")?;
    if frames > MAX_FRAMES {
        return Err("a source is too long".into());
    }
    let frames = frames as usize;
    match source["kind"].as_str() {
        Some("tones") => {
            let partials = source["partials"]
                .as_array()
                .ok_or("tones without partials")?
                .iter()
                .map(|p| Ok((whole(p, "hz")?, real(p, "amp")? as f32)))
                .collect::<Result<Vec<_>, String>>()?;
            let level = real(source, "noise")? as f32;
            Ok(tones(whole(source, "seed")?, frames, &partials, level))
        }
        Some("noise") => Ok(noise(
            whole(source, "seed")?,
            frames,
            real(source, "amp")? as f32,
        )),
        Some("clicks") => Ok(clicks(
            real(source, "bpm")?,
            frames,
            real(source, "amp")? as f32,
        )),
        Some("silence") => Ok(vec![0.0; frames * 2]),
        other => Err(format!("unknown source kind {other:?}")),
    }
}

pub fn generate(source: &Value) -> Result<Source, String> {
    if source["kind"].as_str() != Some("stems") {
        return Ok(Source::Track(Arc::new(track(source)?)));
    }
    let parts = source["parts"]
        .as_array()
        .ok_or("stems without parts")?
        .iter()
        .map(|part| track(part).map(Arc::new))
        .collect::<Result<Vec<_>, _>>()?;
    let parts: [Arc<Vec<f32>>; 4] = parts
        .try_into()
        .map_err(|_| "stems need four parts".to_string())?;
    Ok(Source::Stems(Box::new(parts)))
}

#[cfg(test)]
mod tests {
    use super::*;

    /// The check value of the script format.
    #[test]
    fn tones_match_the_check_value() {
        let samples = tones(1, 3, &[(110, 0.22), (1200, 0.18), (7500, 0.10)], 0.01);
        let bits: Vec<u32> = samples.iter().map(|s| s.to_bits()).collect();
        assert_eq!(
            bits,
            [
                0xBF00_EFFA,
                0xBE79_E891,
                0xBED6_A634,
                0xBE21_5E81,
                0xBEAB_7F0C,
                0xBDA3_EADF
            ]
        );
    }

    #[test]
    fn a_click_starts_at_full_level_and_flips_every_24_frames() {
        let samples = clicks(120.0, 24_100, 0.5);
        assert_eq!(samples[0], 0.5);
        assert!(samples[48] < 0.0);
        assert_eq!(samples[96 * 2], 0.0);
        // 120 BPM is a period of 24000 frames.
        assert_eq!(samples[24_000 * 2], 0.5);
    }

    #[test]
    fn stems_need_four_parts() {
        let source =
            serde_json::json!({"kind": "stems", "parts": [{"kind": "silence", "frames": 1}]});
        assert!(generate(&source).is_err());
    }
}
