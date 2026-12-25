# Audio engine

Part of the [architecture overview](README.md).

Decoding, decks, effects and mixing. The mix runs on its own real-time audio thread. It also holds the DSP primitives shared with analysis.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.App.Audio`](../../src/Sholto.App.Audio/README.md) | Decoding and playback: `Deck`, `DeckMixer`, `CueOutputRouter`, effects, `TrackAnalysis`, `BatchAnalyzer`, PipeWire routing, mix recording, dropout watching. |
| [`Sholto.App.Dsp`](../../src/Sholto.App.Dsp/README.md) | Shared DSP primitives: waveform and EQ crossover frequencies, the equal-power crossfade curve. |

## Two engines

The C# engine is the default and is what the rest of this page describes. A second engine, written in Rust (`native/`), is
**experimental** and **off by default**; it is chosen with `SHOLTO_AUDIO_ENGINE=native`. When its library,
`libsholto_engine.so`, is missing or cannot be used, Sholto plays through the C# engine.

```mermaid
flowchart LR
    App["Sholto core<br/>(decks, mixer)"] --> CSharp["C# engine<br/>(default)"]
    App -.->|SHOLTO_AUDIO_ENGINE=native| Rust["Rust engine<br/>(experimental)"]
    CSharp --> Card["Sound card"]
    Rust -.-> Card
```

Decoding, analysis and everything that decides what the decks do stay in C#. Only the making of sound has two versions:

| Folder | What it is |
|---|---|
| `native/sholto-dsp` | The per-sample code: effects, resampling, mixing, limiter. |
| `native/sholto-engine` | The engine and its C interface; builds `libsholto_engine.so`. |
| `native/sholto-engine-cli` | Plays the scenario scripts with no sound card and no .NET. |

The rules of the sound thread on the Rust side, and what enforces each, are in [native/README.md](../../native/README.md).
How to build it, and how the two engines are compared: [developers](../developers.md#the-rust-sound-engine).

## Project references

- `Sholto.App.Audio` references Data, Music, App.Analysis, App.Dsp (plus NAudio, NLayer, SoundFlow).
- `Sholto.App.Dsp` references nothing.

## Threads and processes

The main process: UI thread for control, the real-time audio thread for mixing, background threads for batch work and watching.

- `Sholto.App.Audio`: The real-time audio thread (promoted through rtkit; it reads the settings the UI thread writes). Also `sholto-xrun-watch`, the mix-recording writer thread, and batch analysis on the `sholto-bg-N` threads. Commands reach it from the UI thread.
- `Sholto.App.Dsp`: Pure functions; they run on the caller's thread, including the audio thread.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **A.** `Deck` and `DeckMixer` take parameter and transport changes from the UI thread. `CueOutputRouter.GenerateAudio` mixes the decks on the real-time audio thread and writes to SoundFlow output. The thread is promoted through rtkit and reads the settings the UI thread writes.
  Gain staging is deliberate: every SoundFlow component's -3 dB centre-pan law is cancelled to exactly unity
  (`SoundComponentUnityGainExtensions`: the deck's player and mixer, the router, the device's master mixer), the router applies
  one headroom gain (`GainStagingOptions.HeadroomDb`, -6 dB) to master and cue, and each bus ends in a look-ahead `PeakLimiter`
  (ceiling -1 dBFS, 1.5 ms look-ahead, which is also its latency). Bench renders the router directly and gets the same samples.
  The filter's drive and CRUSH's bit grid keep their old voicing through `EffectDriveOptions.InputReference`.
- **B.** `BatchAnalyzer` skips tracks whose analysis is stored, otherwise decodes and calls the analysers on `sholto-bg-N` threads. It starts no new song while a deck plays.
- **C.** `StemDecoder` reads the four stem files at their true level (it multiplies by the divisors in `stems.json`), `CheckedStemMixtureBalancer` rebuilds Other as track minus the other three if the stems match the track (`StemMixtureOptions`), `TrackAnalysis` fires `StemsReady`, and the deck switches to stem mode. The stem-mix provider is built off the app thread and handed to the deck's player through `HandoverFeed`, one reference swap the audio thread makes at its next read; track and stem samples come from the shared `BufferPool<float>` and go back to it when the track comes off, so loads do not feed the GC while another deck plays (`PlayingDecksGcLatency` also keeps the GC in `SustainedLowLatency` then).

## Known layering exceptions

- `Sholto.App.Audio` references `Sholto.App.Analysis`. The real-time engine depends on analysis, and `EngineAudio.SampleRate` lives in Analysis.
- `Sholto.App.Dsp` has no test project.
