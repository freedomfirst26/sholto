//! The generators of `docs/plans/rust-engine/frozen/script-format.md`: integer and IEEE basic operations only, so the
//! C# player makes the same bits. All sources are interleaved stereo. The one source that is not generated, `wav`, reads
//! a file (an addition to version 1, for real music).

use std::path::Path;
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

/// The samples of a 16-bit PCM, stereo, 48 kHz WAV file, each the integer divided by 32768. The division is by a power
/// of two, so it is exact and `ScriptWavReader` in the C# player makes the same bits. Anything else is refused.
pub fn wav(bytes: &[u8]) -> Result<Vec<f32>, String> {
    let u16_at = |data: &[u8], at: usize| {
        data.get(at..at + 2)
            .and_then(|b| <[u8; 2]>::try_from(b).ok())
            .map(u16::from_le_bytes)
    };
    let u32_at = |data: &[u8], at: usize| {
        data.get(at..at + 4)
            .and_then(|b| <[u8; 4]>::try_from(b).ok())
            .map(u32::from_le_bytes)
    };
    if bytes.get(0..4) != Some(b"RIFF".as_slice()) || bytes.get(8..12) != Some(b"WAVE".as_slice()) {
        return Err("not a WAV file".into());
    }
    let (mut format, mut data) = (None, None);
    let mut at = 12;
    while at + 8 <= bytes.len() && (format.is_none() || data.is_none()) {
        let size = u32_at(bytes, at + 4).ok_or("cut short")? as usize;
        let body = (at + 8)
            .checked_add(size)
            .and_then(|end| bytes.get(at + 8..end))
            .ok_or("a chunk runs past the end of the file")?;
        match bytes.get(at..at + 4) {
            Some(b"fmt ") if format.is_none() => format = Some(body),
            Some(b"data") if data.is_none() => data = Some(body),
            _ => {}
        }
        // A chunk of odd length is followed by one byte of padding.
        at += 8 + size + (size & 1);
    }
    let format = format.ok_or("no fmt chunk")?;
    let data = data.ok_or("no data chunk")?;
    let shape = (
        u16_at(format, 0),
        u16_at(format, 2),
        u32_at(format, 4),
        u16_at(format, 14),
    );
    if shape != (Some(1), Some(2), Some(SAMPLE_RATE as u32), Some(16)) {
        return Err("only 16-bit PCM, stereo, 48000 Hz is read".into());
    }
    if data.is_empty() || data.len() % 4 != 0 {
        return Err("the data is empty or not whole stereo frames".into());
    }
    if data.len() as u64 / 4 > MAX_FRAMES {
        return Err("a source is too long".into());
    }
    Ok(data
        .chunks_exact(2)
        .filter_map(|b| <[u8; 2]>::try_from(b).ok())
        .map(|b| f32::from(i16::from_le_bytes(b)) / 32768.0)
        .collect())
}

/// One generator, or a file, that makes a track. `folder` is the script's own, for a file's relative path.
fn track(source: &Value, folder: &Path) -> Result<Vec<f32>, String> {
    if source["kind"].as_str() == Some("wav") {
        let path = source["path"].as_str().ok_or("wav without a path")?;
        let path = folder.join(path);
        return std::fs::read(&path)
            .map_err(|e| e.to_string())
            .and_then(|bytes| wav(&bytes))
            .map_err(|e| format!("{}: {e}", path.display()));
    }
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

pub fn generate(source: &Value, folder: &Path) -> Result<Source, String> {
    if source["kind"].as_str() != Some("stems") {
        return Ok(Source::Track(Arc::new(track(source, folder)?)));
    }
    let parts = source["parts"]
        .as_array()
        .ok_or("stems without parts")?
        .iter()
        .map(|part| track(part, folder).map(Arc::new))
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
        assert!(generate(&source, Path::new(".")).is_err());
    }

    /// A WAV file of these samples, with an odd-length chunk before the data to be stepped over.
    fn wav_file(channels: u16, rate: u32, samples: &[i16]) -> Vec<u8> {
        let mut out = b"RIFF\0\0\0\0WAVEfmt ".to_vec();
        out.extend(16_u32.to_le_bytes());
        out.extend(1_u16.to_le_bytes());
        out.extend(channels.to_le_bytes());
        out.extend(rate.to_le_bytes());
        out.extend((rate * u32::from(channels) * 2).to_le_bytes());
        out.extend((channels * 2).to_le_bytes());
        out.extend(16_u16.to_le_bytes());
        out.extend(b"LIST\x03\0\0\0abc\0data");
        out.extend((samples.len() as u32 * 2).to_le_bytes());
        out.extend(samples.iter().flat_map(|s| s.to_le_bytes()));
        out
    }

    #[test]
    fn a_wav_sample_is_the_integer_over_32768() {
        let samples = wav(&wav_file(2, 48_000, &[0, 1, -32768, 32767])).expect("readable");
        let bits: Vec<u32> = samples.iter().map(|s| s.to_bits()).collect();
        assert_eq!(bits, [0, 0x3800_0000, 0xBF80_0000, 0x3F7F_FE00]);
    }

    #[test]
    fn a_wav_of_another_shape_or_cut_short_is_refused() {
        assert!(wav(&wav_file(1, 48_000, &[0, 0])).is_err());
        assert!(wav(&wav_file(2, 44_100, &[0, 0])).is_err());
        assert!(wav(&wav_file(2, 48_000, &[0])).is_err());
        assert!(wav(&wav_file(2, 48_000, &[])).is_err());
        let whole = wav_file(2, 48_000, &[0, 0]);
        assert!(wav(&whole[..whole.len() - 1]).is_err());
        assert!(wav(b"not a wave").is_err());
        assert!(
            generate(
                &serde_json::json!({"kind": "wav", "path": "no-such-file.wav"}),
                Path::new(".")
            )
            .is_err()
        );
    }
}
