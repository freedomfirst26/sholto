# Scenario script format, version 1

One script is one JSON file in `tests/golden-corpus/scripts/`, named `<name>.json`. The same file is run on the C#
engine (through the seam) and on the Rust engine, and the outputs are compared. The shape is defined by
`scripts/script.schema.json`; this page says what it means.

## The file

| Field | Meaning |
|---|---|
| `version` | 1 |
| `name`, `description` | the file name without `.json`; one sentence |
| `level` | `exact`: every output sample bit-identical. `maths`: within 1e-4 (the script reaches the maths library while rendering; plan section 6.1, level C) |
| `decks` | number of decks, 1 to 4, numbered from 0 |
| `channels` | 2, or 4 (channels 3 and 4 are the headphone cue) |
| `block_frames` | device buffer length |
| `sources` | named generators |
| `steps` | orders and renders, run in list order |

There is no level B: the sinc read is reachable bit for bit (`findings/dotnet-arithmetic.md`).

## Running

- Engine options are the defaults of the C# options classes (headroom, limiter, varispeed, key lock, loop fade, trim,
  effect drive, pad effects). The sample rate is 48000.
- Every deck starts empty and paused, speed 1, key lock **off**, no loop, stem gains 1, master gain 1, cue off, every
  effect at its default. MASTER CUE is off and the headphones MIX knob has not been turned.
- `render N` produces N frames as consecutive blocks of `block_frames`; a remainder is one shorter block. Each `render`
  step starts a new block. Block boundaries are part of the result (speed ramps across a block), so split exactly so.
- Orders between two renders take effect at the start of the next block, in list order.
- The offline path is the whole device callback: decks, effects, faders, cue bus, headroom, limiters. No sound card.

## Orders

Names follow the draft C ABI (`sh_deck_<op>`, `sh_bus_<op>`). Buffers are named sources instead of pointers, and
effects are named by id instead of number (the ABI number is the position in the chain table below, from 0).

| `op` | Fields | Notes |
|---|---|---|
| `load_track` | `deck`, `track` | a source that is not `stems` |
| `switch_to_stems` | `deck`, `stems`, `now` | after `load_track`. `now` = the deck is not playing: swap at once, else at the next block |
| `unload` | `deck` | |
| `play` | `deck`, `playing` | `false` pauses |
| `seek` | `deck`, `sample` | **interleaved** sample (frame x 2), even; past the end is clamped by the engine |
| `set_speed` | `deck`, `speed` | |
| `set_key_lock` | `deck`, `on` | |
| `set_loop` | `deck`, `active`, `start_sample`, `end_sample` | interleaved samples, even; only on a stem deck; `active: false` removes it |
| `set_stem_gain` | `deck`, `stem`, `gain` | 0 drums, 1 vocals, 2 bass, 3 other |
| `set_master_gain` | `deck`, `gain` | channel fader x crossfader, 0 to 1 |
| `set_cue` | `deck`, `on` | |
| `set_effect_param` | `deck`, `effect`, `param`, `value` | table below |
| `set_effect_tempo` | `deck`, `bpm` | every tempo-synced effect: echo, roll, reverb, flanger, filtersweep |
| `set_grid` | `deck`, `has_grid`, `anchor_sec`, `beat_period_sec` | for the trans gate |
| `reset_effect` | `deck`, `effect` | an effect id, or `all` |
| `set_master_cue` | `on` | |
| `set_headphone_mix` | `set`, `cue`, `master` | `set: false` = the knob has not been turned; `cue` and `master` are then ignored |
| `render` | `frames` | |

Where a number may be not-a-number or infinite it is written `"nan"`, `"inf"`, `"-inf"`.

A script sends `set_effect_tempo` before it switches a synced effect on, and does not send it while an echo that was on
is off and ringing out (the app's mixer skips the echo then, so the two engines would be asked different things).

The recording tap, device orders and events other than end of track are not in scripts.

### Effects and parameters

Listed in chain order (trim = 0 to filter = 9). The ranges are the effect table's; not every effect class enforces them. Every effect also has `100` = Mix (0 to 1, default 1).

| `effect` | `param`: name, range, default |
|---|---|
| `trim` | 1 Position 0 to 1 (0.5); 2 AutoGain -24 to 24 dB (0) |
| `eq3` | 0 Low, 1 Mid, 2 High: linear gain 0 to 2 (1) |
| `echo` | 0 Enabled; 1 Beats 0.125 to 4 (0.5) |
| `roll` | 0 Enabled; 1 Beats 0.0625 to 4 (0.25) |
| `crush` | 0 Enabled; 1 Amount 0 to 1 (0.5) |
| `trans` | 0 Enabled; 1 Beats 0.0625 to 1 (0.25) |
| `reverb` | 0 Enabled; 1 Beats 1 to 16 (4) |
| `flanger` | 0 Enabled; 1 Beats 1 to 32 (16) |
| `filtersweep` | 0 Enabled; 1 Beats 1 to 32 (8) |
| `filter` | 0 Position 0 to 1 (0.5 = off) |

## Sources

Generators use only integer arithmetic and IEEE basic operations, so both languages make the same bits. No maths
library, no fused multiply-add. All arithmetic on samples is `f32`, in the order written; `amp` and `noise` are parsed
as `f64` and converted to `f32`. All sources are interleaved stereo.

**Noise generator** (used by `tones` and `noise`): 32-bit state `s = seed * 2654435761 + 1` (wrapping; 1 if that is 0).
Each value: `s ^= s << 13; s ^= s >> 17; s ^= s << 5;` then `v = ((s >> 8) - 8388608) / 8388608`. One value for the
left sample, then one for the right, frame by frame.

**`tones`**: for partial `hz`, `inc = floor(hz * 2^32 / 48000)` (64-bit integer). At frame `n`,
`phase = n * inc + off` (wrapping 32-bit), `off` = 0 for left and `0x20000000` for right. Triangle wave:
`p = phase >> 8`; `t = p < 0x800000 ? p : 0x1000000 - p`; `tri = (t - 0x400000) / 4194304`. A sample is
`acc = 0; for each partial: acc = acc + tri * amp;` then `acc = acc + v * noise` (the generator advances even when
`noise` is 0).

**`noise`**: `v * amp`.

**`clicks`**: `period = floor(2880000 / bpm + 0.5)` frames; `k = n mod period`. If `k < 96`:
`(amp * ((96 - k) / 96)) * sign`, `sign` = +1 when `k / 24` (integer) is even, else -1. Otherwise 0. Same both sides.

**`silence`**: zeros.

**`wav`** (an addition, for real music; no script in `scripts/` uses it): `path` names a WAV file, relative to the folder
the script is in. The file must be RIFF/WAVE, format tag 1 (PCM), 16 bits, 2 channels, 48000 Hz, with at least one
frame, whole frames only, at most ten minutes; anything else, or a missing file, is an error. Each sample is the signed
little-endian 16-bit integer converted to `f32` and divided by `32768.0`, which is exact, so both players make the same
bits. There is no `frames` field: the length is the file's. A `wav` may also be a part of `stems`.

**`stems`**: four sources in the order drums, vocals, bass, other. Each part has its own seed and length.

**Check value.** `tones`, seed 1, partials (110, 0.22), (1200, 0.18), (7500, 0.10), noise 0.01: the first six `f32`
values (L, R, L, R, L, R) as bits are `BF00EFFA BE79E891 BED6A634 BE215E81 BEAB7F0C BDA3EADF`.

## What a run writes

- `<name>.f32`: every block's interleaved output, little-endian `f32`, concatenated.
- `<name>.state.f64`: after every block, for each deck in order, five little-endian `f64`: position (interleaved
  samples), playing (0 or 1), loaded (0 none, 1 track, 2 stems), end-of-track events so far, and the post-fader peak
  taken (and cleared) after that block.

Positions are compared exactly at both levels. At level `maths`, samples and peaks are within 1e-4.
