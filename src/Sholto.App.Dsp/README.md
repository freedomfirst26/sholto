# Sholto.App.Dsp

Shared DSP primitives: waveform and EQ crossover frequencies, the equal-power crossfade curve, the snapping one-pole smoother (`SmoothingExtensions`) and the
subnormal flush for filter and delay state (`DenormalExtensions`).

- **Depends on:** nothing.
- **Runs on:** Pure functions; they run on the caller's thread, including the audio thread.
- **Layer:** [Audio engine](../../docs/architecture/audio-engine.md), part of the [architecture overview](../../docs/architecture/README.md).
