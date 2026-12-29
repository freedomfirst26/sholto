# Audio engine

Part of the [architecture overview](README.md).

Decoding, decks, effects and mixing. The mix runs on its own real-time audio thread. It also holds the DSP primitives shared with analysis.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.App.Audio`](../../src/Sholto.App.Audio/README.md) | Decoding and playback: `Deck`, `DeckMixer`, `TrackAnalysis`, `BatchAnalyzer`, PipeWire routing, mix recording, dropout watching. |
| [`Sholto.App.Dsp`](../../src/Sholto.App.Dsp/README.md) | Shared DSP primitives: waveform and EQ crossover frequencies, the equal-power crossfade curve. |

## The sound engine

Sound is made by an engine written in Rust (`native/`), shipped as `libsholto_engine.so`. Decoding, analysis and
everything that decides what the decks do stay in C#; `Sholto.App.Audio.Native` sends those decisions to the engine.

```mermaid
flowchart LR
    App["Sholto core<br/>(decks, mixer)"] --> Native["Sholto.App.Audio.Native"]
    Native --> Rust["Rust engine"]
    Rust --> Card["Sound card"]
```

| Folder | What it is |
|---|---|
| `native/sholto-dsp` | The per-sample code: effects, resampling, mixing, limiter. |
| `native/sholto-engine` | The engine and its C interface; builds `libsholto_engine.so`. |
| `native/sholto-engine-cli` | Plays the scenario scripts with no sound card and no .NET. |

The library is committed in `native/prebuilt`, so building Sholto needs no Rust. The rules of the sound thread, and what
enforces each, are in [native/README.md](../../native/README.md). How to change and build it:
[developers](../developers.md#the-rust-sound-engine).

When the file is missing or belongs to another version, Sholto shows a small window that says so and does not start.

## Project references

- `Sholto.App.Audio` references Data, Music, App.Analysis, App.Dsp (plus NAudio, NLayer).
- `Sholto.App.Dsp` references nothing.

## Threads and processes

The main process: UI thread for control, the engine's real-time audio thread for mixing, background threads for batch work and watching.

- `Sholto.App.Audio`: The engine's real-time audio thread (promoted through rtkit). Also `sholto-xrun-watch`, the mix-recording writer thread, and batch analysis on the `sholto-bg-N` threads. Commands reach it from the UI thread.
- `Sholto.App.Dsp`: Pure functions; they run on the caller's thread, including the audio thread.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **A.** `Deck` and `DeckMixer` take parameter and transport changes from the UI thread and queue them as orders to the
  engine, which applies them at its next block, mixes the decks on the real-time audio thread and writes to the sound card.
  What it reports back is read once a frame. The engine applies one headroom gain (`GainStagingOptions.HeadroomDb`, -6 dB)
  to master and cue, and each bus ends in a look-ahead limiter (ceiling -1 dBFS, 1.5 ms look-ahead, which is also its
  latency). The filter's drive and CRUSH's bit grid keep their old voicing through `EffectDriveOptions.InputReference`.
- **B.** `BatchAnalyzer` skips tracks whose analysis is stored, otherwise decodes and calls the analysers on `sholto-bg-N` threads. It starts no new song while a deck plays.
- **C.** `StemDecoder` reads the four stem files at their true level (it multiplies by the divisors in `stems.json`), `CheckedStemMixtureBalancer` rebuilds Other as track minus the other three if the stems match the track (`StemMixtureOptions`), `TrackAnalysis` fires `StemsReady`, and the deck switches to stem mode. The stems are prepared off the app thread and handed to the engine, which swaps to them at its next block; track and stem samples come from the shared `BufferPool<float>` and go back to it when the track comes off, so loads do not feed the GC while another deck plays (`PlayingDecksGcLatency` also keeps the GC in `SustainedLowLatency` then).

## Known layering exceptions

- `Sholto.App.Audio` references `Sholto.App.Analysis`. The real-time engine depends on analysis, and `EngineAudio.SampleRate` lives in Analysis.
- `Sholto.App.Dsp` has no test project.
