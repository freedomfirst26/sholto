//! Runs a scenario script (version 1) and writes what the format asks for.

use std::collections::HashMap;
use std::path::Path;

use serde_json::Value;
use sholto_engine::abi::*;

use crate::engine::Engine;
use crate::sources::{self, Source};

/// Effect names in chain order; the position is the ABI number.
const EFFECTS: [&str; 10] = [
    "trim",
    "eq3",
    "echo",
    "roll",
    "crush",
    "trans",
    "reverb",
    "flanger",
    "filtersweep",
    "filter",
];

/// What a script makes.
pub struct Rendered {
    pub channels: u32,
    /// Every block's interleaved output.
    pub samples: Vec<f32>,
    /// After every block, five values for each deck.
    pub state: Vec<f64>,
}

fn whole(step: &Value, field: &str) -> Result<u64, String> {
    step[field]
        .as_u64()
        .ok_or_else(|| format!("step without a whole number `{field}`: {step}"))
}

fn index(step: &Value, field: &str) -> Result<u32, String> {
    u32::try_from(whole(step, field)?).map_err(|_| format!("`{field}` too large: {step}"))
}

fn flag(step: &Value, field: &str) -> Result<bool, String> {
    step[field]
        .as_bool()
        .ok_or_else(|| format!("step without a true or false `{field}`: {step}"))
}

/// A number, or "nan", "inf", "-inf".
fn number(step: &Value, field: &str) -> Result<f64, String> {
    let value = &step[field];
    match value.as_str() {
        Some("nan") => Ok(f64::NAN),
        Some("inf") => Ok(f64::INFINITY),
        Some("-inf") => Ok(f64::NEG_INFINITY),
        _ => value
            .as_f64()
            .ok_or_else(|| format!("step without a number `{field}`: {step}")),
    }
}

fn text<'a>(step: &'a Value, field: &str) -> Result<&'a str, String> {
    step[field]
        .as_str()
        .ok_or_else(|| format!("step without `{field}`: {step}"))
}

/// `None` for a name the chain does not have.
fn effect(step: &Value) -> Result<Option<u32>, String> {
    let name = text(step, "effect")?;
    Ok(EFFECTS
        .iter()
        .position(|&known| known == name)
        .map(|position| position as u32))
}

/// What the C# script player keeps for one deck, as the deck's control code does, and puts on each new track or
/// stem mix (`Scripts/ScriptPlayer.cs`).
#[derive(Clone, Copy, Debug)]
struct Deck {
    speed: f32,
    key_lock: bool,
    stem_gains: [f32; 4],
    loaded: bool,
    stems: bool,
    playing: bool,
}

impl Default for Deck {
    fn default() -> Self {
        Self {
            speed: 1.0,
            key_lock: false,
            stem_gains: [1.0; 4],
            loaded: false,
            stems: false,
            playing: false,
        }
    }
}

/// The speed and Key lock of a deck, again.
fn resend(engine: &Engine, deck: u32, kept: &Deck) -> Result<(), String> {
    let (speed, on) = (kept.speed, u32::from(kept.key_lock));
    // SAFETY: `order` passes a live handle and a null `out_seq`; so does every call below.
    engine.order(|e, seq| unsafe { sh_deck_set_speed(e, deck, speed, seq) })?;
    // SAFETY: as above.
    engine.order(|e, seq| unsafe { sh_deck_set_key_lock(e, deck, on, seq) })
}

/// Queues one step that is not a render.
fn order(
    engine: &mut Engine,
    decks: &mut [Deck],
    sources: &HashMap<String, Source>,
    step: &Value,
) -> Result<(), String> {
    let op = text(step, "op")?;
    match op {
        "set_master_cue" => {
            let on = u32::from(flag(step, "on")?);
            // SAFETY: as above.
            return engine.order(|e, seq| unsafe { sh_bus_set_master_cue(e, on, seq) });
        }
        "set_headphone_mix" => {
            let set = u32::from(flag(step, "set")?);
            let (cue, master) = if set == 1 {
                (number(step, "cue")? as f32, number(step, "master")? as f32)
            } else {
                (0.0, 0.0)
            };
            // SAFETY: as above.
            return engine
                .order(|e, seq| unsafe { sh_bus_set_headphone_mix(e, set, cue, master, seq) });
        }
        _ => {}
    }
    let deck = index(step, "deck")?;
    let source = |field: &str| {
        let name = text(step, field)?;
        sources
            .get(name)
            .ok_or_else(|| format!("unknown source {name}"))
    };
    let kept = decks
        .get_mut(deck as usize)
        .ok_or_else(|| format!("no deck {deck}"))?;
    match op {
        "load_track" => match source("track")? {
            Source::Track(track) => {
                engine.load_track(deck, track)?;
                (kept.stem_gains, kept.loaded) = ([1.0; 4], true);
                (kept.stems, kept.playing) = (false, false);
                resend(engine, deck, kept)
            }
            Source::Stems(_) => Err("load_track takes a source that is not stems".into()),
        },
        "switch_to_stems" => {
            match source("stems")? {
                Source::Stems(stems) => {
                    let now = flag(step, "now")?;
                    if now == kept.playing {
                        return Err("switch_to_stems: `now` must be true exactly when the deck is not playing".into());
                    }
                    // Stems over stems is a new mix: every gain starts again.
                    if kept.stems {
                        kept.stem_gains = [1.0; 4];
                    }
                    resend(engine, deck, kept)?;
                    for (stem, gain) in (0..).zip(kept.stem_gains) {
                        // SAFETY: as above.
                        engine.order(|e, seq| unsafe {
                            sh_deck_set_stem_gain(e, deck, stem, gain, seq)
                        })?;
                    }
                    (kept.loaded, kept.stems) = (true, true);
                    engine.switch_to_stems(deck, stems, now)
                }
                Source::Track(_) => Err("switch_to_stems takes stems".into()),
            }
        }
        "unload" => {
            kept.stem_gains = [1.0; 4];
            (kept.loaded, kept.stems, kept.playing) = (false, false, false);
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_unload(e, deck, seq) })
        }
        "play" => {
            let on = flag(step, "playing")?;
            kept.playing = on && kept.loaded;
            let playing = u32::from(on);
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_play(e, deck, playing, seq) })
        }
        "seek" => {
            let sample = whole(step, "sample")?;
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_seek(e, deck, sample, seq) })
        }
        "set_speed" => {
            let speed = number(step, "speed")? as f32;
            kept.speed = speed;
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_set_speed(e, deck, speed, seq) })?;
            // A script's speed is the tempo fader's too (amendment 43).
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_set_tempo_speed(e, deck, speed, seq) })
        }
        "set_key_lock" => {
            kept.key_lock = flag(step, "on")?;
            let on = u32::from(kept.key_lock);
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_set_key_lock(e, deck, on, seq) })
        }
        "set_loop" => {
            let active = u32::from(flag(step, "active")?);
            let (start, end) = if active == 1 {
                (whole(step, "start_sample")?, whole(step, "end_sample")?)
            } else {
                (0, 0)
            };
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_set_loop(e, deck, active, start, end, seq) })
        }
        "set_stem_gain" => {
            let stem = index(step, "stem")?;
            let gain = number(step, "gain")? as f32;
            if let Some(slot) = kept.stem_gains.get_mut(stem as usize) {
                *slot = gain;
            }
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_set_stem_gain(e, deck, stem, gain, seq) })
        }
        "set_master_gain" => {
            let gain = number(step, "gain")? as f32;
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_set_master_gain(e, deck, gain, seq) })
        }
        "set_cue" => {
            let on = u32::from(flag(step, "on")?);
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_set_cue(e, deck, on, seq) })
        }
        "set_effect_param" => {
            // An effect the chain does not have is left alone, as in the C#.
            let Some(effect) = effect(step)? else {
                return Ok(());
            };
            let param = index(step, "param")?;
            let value = number(step, "value")?;
            // SAFETY: as above.
            engine.order(|e, seq| unsafe {
                sh_deck_set_effect_param(e, deck, effect, param, value, seq)
            })
        }
        "set_effect_tempo" => {
            let bpm = number(step, "bpm")?;
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_set_effect_tempo(e, deck, bpm, seq) })
        }
        "set_grid" => {
            let has_grid = u32::from(flag(step, "has_grid")?);
            let anchor = if has_grid == 1 {
                number(step, "anchor_sec")?
            } else {
                0.0
            };
            let period = number(step, "beat_period_sec")?;
            // SAFETY: as above.
            engine
                .order(|e, seq| unsafe { sh_deck_set_grid(e, deck, has_grid, anchor, period, seq) })
        }
        "reset_effect" => {
            let which = if text(step, "effect")? == "all" {
                SH_ALL_EFFECTS
            } else {
                let Some(effect) = effect(step)? else {
                    return Ok(());
                };
                effect
            };
            // SAFETY: as above.
            engine.order(|e, seq| unsafe { sh_deck_reset_effect(e, deck, which, seq) })
        }
        other => Err(format!("unknown op {other}")),
    }
}

/// Runs the script's steps on a fresh engine. `folder` is the script's own, for the files its sources name.
pub fn run(script: &Value, folder: &Path) -> Result<Rendered, String> {
    if script["version"].as_u64() != Some(1) {
        return Err("not a version 1 script".into());
    }
    let decks = index(script, "decks")?;
    let channels = index(script, "channels")?;
    let block = index(script, "block_frames")?;
    if !(1..=4).contains(&decks) || !matches!(channels, 2 | 4) || !(1..=4096).contains(&block) {
        return Err("decks, channels or block_frames out of range".into());
    }
    let sources = script["sources"]
        .as_object()
        .ok_or("no sources")?
        .iter()
        .map(|(name, source)| Ok((name.clone(), sources::generate(source, folder)?)))
        .collect::<Result<HashMap<_, _>, String>>()?;
    let mut engine = Engine::new(decks, block)?;
    let mut rendered = Rendered {
        channels,
        samples: Vec::new(),
        state: Vec::new(),
    };
    let mut kept = vec![Deck::default(); decks as usize];
    let mut buffer = vec![0.0_f32; block as usize * channels as usize];
    for step in script["steps"].as_array().ok_or("no steps")? {
        if step["op"].as_str() != Some("render") {
            order(&mut engine, &mut kept, &sources, step)?;
            continue;
        }
        let mut left = whole(step, "frames")?;
        while left > 0 {
            let frames = left.min(u64::from(block));
            left -= frames;
            let Some(out) = buffer.get_mut(..frames as usize * channels as usize) else {
                return Err("block larger than the buffer".into());
            };
            engine.render(out, channels)?;
            rendered.samples.extend_from_slice(out);
            for deck in 0..decks {
                let state = engine.deck_state(deck)?;
                if let Some(deck) = kept.get_mut(deck as usize) {
                    deck.playing = state.playing;
                }
                rendered.state.extend([
                    state.position,
                    f64::from(u8::from(state.playing)),
                    state.loaded as f64,
                    state.ends as f64,
                    f64::from(state.peak),
                ]);
            }
        }
    }
    Ok(rendered)
}

fn write_wav(path: &Path, rendered: &Rendered) -> Result<(), hound::Error> {
    let spec = hound::WavSpec {
        channels: rendered.channels as u16,
        sample_rate: sources::SAMPLE_RATE as u32,
        bits_per_sample: 32,
        sample_format: hound::SampleFormat::Float,
    };
    let mut writer = hound::WavWriter::create(path, spec)?;
    for &sample in &rendered.samples {
        writer.write_sample(sample)?;
    }
    writer.finalize()
}

/// Writes `out`, and beside it `<stem>.f32` and `<stem>.state.f64`.
pub fn play_file(script: &Path, out: &Path) -> Result<(), String> {
    let named = |path: &Path, error: &dyn std::fmt::Display| format!("{}: {error}", path.display());
    let json = std::fs::read(script).map_err(|e| named(script, &e))?;
    let json: Value = serde_json::from_slice(&json).map_err(|e| named(script, &e))?;
    let folder = script.parent().unwrap_or(Path::new("."));
    let rendered = run(&json, folder)?;
    write_wav(out, &rendered).map_err(|e| named(out, &e))?;
    let raw = out.with_extension("f32");
    let bytes: Vec<u8> = rendered
        .samples
        .iter()
        .flat_map(|s| s.to_le_bytes())
        .collect();
    std::fs::write(&raw, bytes).map_err(|e| named(&raw, &e))?;
    let state = out.with_extension("state.f64");
    let bytes: Vec<u8> = rendered
        .state
        .iter()
        .flat_map(|v| v.to_le_bytes())
        .collect();
    std::fs::write(&state, bytes).map_err(|e| named(&state, &e))
}

#[cfg(test)]
mod tests {
    use super::*;

    const CORPUS: &str = concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../tests/golden-corpus/scripts"
    );

    fn corpus() -> Vec<(String, Value)> {
        let mut scripts: Vec<(String, Value)> = std::fs::read_dir(CORPUS)
            .expect("the corpus")
            .map(|entry| entry.expect("an entry").path())
            .filter(|path| {
                let name = path.file_name().and_then(|n| n.to_str()).unwrap_or("");
                name.ends_with(".json") && name != "script.schema.json"
            })
            .map(|path| {
                let json = std::fs::read(&path).expect("readable");
                (
                    path.display().to_string(),
                    serde_json::from_slice(&json).expect("JSON"),
                )
            })
            .collect();
        scripts.sort_by(|a, b| a.0.cmp(&b.0));
        scripts
    }

    fn rendered_frames(script: &Value) -> u64 {
        script["steps"]
            .as_array()
            .expect("steps")
            .iter()
            .filter(|step| step["op"] == "render")
            .filter_map(|step| step["frames"].as_u64())
            .sum()
    }

    #[test]
    fn every_script_in_the_corpus_plays_and_plays_the_same_twice() {
        let scripts = corpus();
        assert!(!scripts.is_empty());
        for (path, script) in scripts {
            let first = run(&script, Path::new(CORPUS)).unwrap_or_else(|e| panic!("{path}: {e}"));
            let again = run(&script, Path::new(CORPUS)).unwrap_or_else(|e| panic!("{path}: {e}"));
            let frames = first.samples.len() as u64 / u64::from(first.channels);
            assert_eq!(frames, rendered_frames(&script), "{path}");
            let bits = |r: &Rendered| r.samples.iter().map(|s| s.to_bits()).collect::<Vec<_>>();
            assert!(bits(&first) == bits(&again), "{path}: not deterministic");
            assert!(first.state == again.state, "{path}: state differs");
        }
    }

    #[test]
    fn a_not_a_number_is_written_as_a_word() {
        let step = serde_json::json!({"speed": "-inf"});
        assert_eq!(number(&step, "speed"), Ok(f64::NEG_INFINITY));
        assert!(number(&step, "value").is_err());
    }
}
