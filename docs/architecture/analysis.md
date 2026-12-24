# Analysis

Part of the [architecture overview](README.md).

Beats, key, waveform peaks and song sections for a track, plus the scheduling that keeps this work off the audio thread.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.App.Analysis`](../../src/Sholto.App.Analysis/README.md) | Analysis domain and orchestration: analysers, analysis stages, stem gate, store and provider interfaces, background scheduling, `EngineAudio.SampleRate`. |
| [`Sholto.App.BeatTracking`](../../src/Sholto.App.BeatTracking/README.md) | In-process beat tracker: a C# implementation of the Beat This! network, with ONNX Runtime on CUDA when the GPU pack loads. |

## Project references

- `Sholto.App.Analysis` references Data, Music, App.Dsp.
- `Sholto.App.BeatTracking` references Analysis, Data, App.GpuPack (plus ONNX Runtime).

## Threads and processes

The main process, `sholto-bg-N` threads and the shared thread pool.

- `Sholto.App.Analysis`: Work runs on the idle-priority `sholto-bg-N` threads (`BackgroundTaskScheduler`).
- `Sholto.App.BeatTracking`: The `sholto-bg-N` threads for a Track List analysis, the shared thread pool for a deck load.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **B.** The analysers (beats from BeatTracking, key, waveform, loudness) run on idle-priority `sholto-bg-N` threads. Results go to `BasicAnalysisStore` and `SqliteKeyAnalysisStore` in Storage. A later deck load asks the same provider chain (a memory cache, then `DbAnalysisProvider` over the store) and gets a cache hit; `TrackAnalysis` then fires `BasicReady` and `KeyReady`.
- **C.** `StemAnalysisStage` runs the worker behind `IStemGate`, which lets one separation run at a time, then decodes the stems and finds the vocal regions. Re-analysing a song goes through `GatedStemSeparator`, behind the same gate.
