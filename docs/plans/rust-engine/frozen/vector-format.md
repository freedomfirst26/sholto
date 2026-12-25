# Unit vector format (frozen, format 1)

`<corpus>` is `tests/golden-corpus`; the vectors folder is made by the export and is not committed.

Reference inputs and outputs recorded from the C# classes. A Rust unit must reproduce them. They are written by

```bash
dotnet run --project tools/Sholto.Interface.Bench -c Release -- export-vectors --out <corpus>/vectors
```

and two runs on one machine give identical bytes. Never edit them by hand.

## Files

```
<corpus>/vectors/<unit>/index.json
<corpus>/vectors/<unit>/<name>.in.f32     input signals
<corpus>/vectors/<unit>/<case>.out.f32    everything one case produced, end to end
```

`.f32` files are raw little-endian IEEE-754 float32 with no header. Stereo signals are interleaved L, R.

## index.json

```json
{ "format": 1, "unit": "sinc-read", "sampleRate": 48000,
  "cases": [ { "name": "speed-2", "setup": { }, "output": "speed-2.out.f32", "steps": [ { "op": "read" } ] } ] }
```

- Each case starts with freshly constructed objects, built from `setup`. Run `steps` in order.
- A **slice** is `{"offset": n, "count": m}`: `m` floats starting at float `n` of the case's `output` file. `output` is absent
  when the case produces no audio.
- Input files are named relative to the unit folder.
- Numbers are exact doubles. An `f32` value is written widened to double, so parsing as f64 and casting to f32 is exact.
  Not-a-number and the infinities are the strings `"NaN"`, `"Infinity"`, `"-Infinity"`.
- In output audio, compare a NaN sample by "is NaN", not by bits.
- **Units of position.** "samples" means interleaved floats (two per frame); "frames" means stereo frames.
- Every output buffer is filled with zeros before the call, unless the unit says the call reads it, so parts a call leaves
  untouched are zeros in the file.
- Options not named in `setup` are the C# defaults.

Ignore keys you do not know. A change to the meaning of a key bumps `format`.

## Units

In each table, "args" are what the step passes in and "results" what it must produce.

### `sinc-kernel` (SincKernel)
setup `{sincTaps, sincPhases, sincCutoff, sincKaiserBeta}` (as requested, before rounding).

| op | results |
|---|---|
| `tables` | `taps`, `phases`; slices `rows`, `rowDeltas`, `fine` |

### `sinc-read` (PolyphaseSincReader.Read over a StereoBufferGrainSource)
setup `{source, length, maxSpeed, sincTaps, sincPhases, sincCutoff, sincKaiserBeta}`. `length` is in floats of `source`.

| op | args | results |
|---|---|---|
| `read` | `maxFrames`, `startSpeed`, `endSpeed`, `rampOffset`, `rampFrames`, `srcFrame` (f64), `boundaryFrame` (f64), `maxSrcFrame` | `written`, `srcFrameAfter` (f64), slice `out` (`2*maxFrames`) |

### `grain-stereo` (StereoBufferGrainSource)
setup `{source, length, frameCount}`.

| op | args | results |
|---|---|---|
| `read` | `startFrame`, `frames` | slice `out` (`2*frames`). The buffer is filled with 9.0 first: every float must be written. |

### `grain-stem` (StemMixGrainSource)
setup `{stems: [drums, vocals, bass, other], length, frameCount}`.

| op | args | results |
|---|---|---|
| `set_mix` | `gains` [4], `looping`, `loopStartFrame`, `loopEndFrame`, `fadeFrames` | |
| `read` | `startFrame`, `frames` | slice `out`, buffer filled with 9.0 first |

### `key-lock` (KeyLockStretcher.Render)
setup `{sourceKind: "stereo"|"stem", source | stems, length, windowFrames, searchFrames, correlationDecimation}` and, for
`stem`, `mix` (the arguments of `set_mix`, applied once before the steps).

| op | args | results |
|---|---|---|
| `reset` | | |
| `render` | `frames` (size of the output buffer), `position` (f64 frames, passed in), `startSpeed`, `endSpeed` | `written`, `positionAfter` (f64), slice `out` (`2*frames`) |

### `scratch-provider` (ScratchDataProvider)
setup `{source, length, maxSpeed, keyLockMinSpeed, keyLockMaxSpeed}`. Sinc and key-lock options are the defaults.

| op | args | results |
|---|---|---|
| `set_speed` | `speed` (may be `"NaN"`) | |
| `set_key_lock` | `on` | |
| `seek` | `offset` (samples) | `position` (samples, read at once) |
| `read` | `samples` (buffer length in floats) | `returned` (floats), `position` (samples after), `endOfStream` (the event fired in this call), slice `out` (`samples`) |

### `stem-provider` (StemMixDataProvider)
setup `{stems, length, loopFadeMs, maxSpeed, keyLockMinSpeed, keyLockMaxSpeed}`. As `scratch-provider`, plus:

| op | args | results |
|---|---|---|
| `set_gain` | `stem` 0..3, `gain` | |
| `set_loop` | `start`, `end` (samples), both null for "no loop" | |
| `build_loop_tail` | `loopEndSample` | |

The loop's wrap tail is only what `build_loop_tail` last captured; `set_loop` does not build it.

### `handover` (HandoverFeed from a ScratchDataProvider to a StemMixDataProvider)
setup `{source, length, stems, stemLength, loopFadeMs}`. Every step has `target`: `"feed"`, `"scratch"` or `"stems"`.

| op | target | args | results |
|---|---|---|---|
| `set_speed`, `set_key_lock` | scratch or stems | as above | |
| `set_gain` | stems | as above | |
| `hand_over` | feed | `now` | `position` (the feed's) |
| `seek` | feed | `offset` | `position` |
| `read` | feed | `samples` | `returned`, `position`, slice `out`. `endOfStream` is not reported: the feed raises no events. |

### Effects: `fx-trim`, `fx-eq`, `fx-color-filter`, `fx-echo`, `fx-roll`, `fx-crush`, `fx-trans`, `fx-reverb`, `fx-flanger`, `fx-sweep`
Each case drives the whole effect (output stage and DSP, the C# `Process`), at 48 kHz.

setup `{input, channels, effectId}` plus the options that effect is built from: `trimMaxDb` (trim); `inputReference`
(color filter, crush); `pad` (the PadEffectOptions, reverb/flanger/sweep); `clock` (trans: whether a position clock is attached).

| op | args | results |
|---|---|---|
| `set_param` | `id`, `value` (id 100 is Mix) | |
| `set_tempo` | `bpm` (beat-synced effects) | |
| `set_grid` | `anchorSec` (or null), `beatPeriodSec` (trans) | |
| `set_clock` | `positionFrames`, `speed`: what the clock answers from now on (trans with `clock`) | |
| `reset` | (RequestReset) | |
| `process` | `frames`, `inputOffset` (float offset into `input`) | slice `out` (`channels*frames`). The buffer holds the input when the call starts. |

`fx-trans`: the delegates answer the values of the last `set_clock` (0 and 1.0 before the first).

### `fx-stage` (EffectOutputStage around a probe DSP)
The probe keeps one previous input per channel: `y = 0.5*x + 0.5*prev; prev = x`. Its reset zeroes `prev`.
setup `{input, channels, skipDspAtMixZero}`.

| op | args | results |
|---|---|---|
| `set_mix` | `value` | |
| `reset` | | |
| `process` | `frames`, `inputOffset` | `resets` (probe resets so far), slice `out` |

### `limiter` (PeakLimiter)
setup `{input, channels, offset, ceilingDb, lookaheadMs, releaseMs, latencyFrames, ceiling}`. The limiter works on channels
`offset` and `offset+1` and leaves the others alone.

| op | args | results |
|---|---|---|
| `process` | `frames`, `inputOffset` | slice `out` (`channels*frames`) |

### `router-mix` (CueOutputRouter.MixDeckInto)
setup `{dest, stereo}`: `dest` is what the device buffer holds before the call, `stereo` the deck's frames.

| op | args | results |
|---|---|---|
| `mix` | `channels`, `frames`, `masterGain`, `cueGain` (both slices start at float 0 of `dest` and `stereo`) | slice `out` (`channels*frames`) |

### `router` (CueOutputRouter.Render with its limiters)
setup `{channels, decks: [files], headroomDb, limiterCeilingDb, limiterLookaheadMs, limiterReleaseMs, masterCue}`.
Every deck's source is pulled on every `render`, muted or not, and advances by the frames rendered. MASTER CUE starts as
`masterCue`; the headphone mix starts as "knob not turned".

| op | args | results |
|---|---|---|
| `set_deck` | `deck` (index), `masterGain`, `cueActive` | |
| `set_master_cue` | `on` | |
| `set_headphone_mix` | `cue`, `master` (both null: knob not turned) | |
| `render` | `frames`, `inputOffset` (float offset into every deck file) | `peaks`: per deck, the post-fader peak it was told, or null when it was not told one; slice `out` (`channels*frames`) |
