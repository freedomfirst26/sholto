# Sholto.Interface.Bench

Dev-only headless interface: renders decks to WAV, measures them, runs scripted scan, gesture and MIDI scenarios as Commands.

- **Depends on:** Data, Music, App, App.Audio, App.Audio.Native, App.BeatTracking, App.Analysis, App.Dsp, App.Library, App.Storage (read-only, for `phrases`), Interface.Controller, Interface.Controller.Mappings (plus SoundFlow; no Avalonia).
- **`channel-test`:** plays a 440 Hz tone on one of a 4-channel device's outputs (`--channel 1-4`), to hear where master and cue land.
- **`load-stall`:** plays deck 1 in real time while deck 2 loads a 5-minute track and its stems; reports late callbacks and each load's GC pause (see [developers.md](../../docs/developers.md#measuring-whether-loading-stalls-the-playing-deck)).
- **`Scratch/`:** `ScratchProbe` winds a platter through the real FLX4 input path and measures how steadily the audio followed (see [developers.md](../../docs/developers.md#measuring-how-smoothly-the-jog-wheel-scrubs)).
- **`--engine managed|native`:** `render`, `headless`, `scratch`, `latency`, `load-stall` and `soak` run on the C# engine (default) or the Rust one (`Engines/`). The Rust one needs `libsholto_engine.so` (`cargo build --release` in `native/`) and fails without it.
- **Runs on:** Its own process. It uses an immediate `IAppThread` and a manual clock, so everything runs on the calling thread.
- **Layer:** [Dev tools](../../docs/architecture/dev-tools.md), part of the [architecture overview](../../docs/architecture/README.md).
