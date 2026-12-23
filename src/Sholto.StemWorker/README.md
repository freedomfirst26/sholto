# Sholto.StemWorker

The `sholto-stems` executable: htdemucs stem separation through ONNX Runtime.

- **Depends on:** nothing (an exe with no project references; Host references it for build order only).
- **Runs on:** Its own process. CUDA when the optional GPU pack is installed, CPU otherwise.
- **Layer:** [External processes](../../docs/architecture/external-processes.md), part of the [architecture overview](../../docs/architecture/README.md).

## What it writes

`<out>/htdemucs/{drums,vocals,bass,other}.wav`, 16-bit stereo at 44.1 kHz, and `stems.json` beside them.

A separated stem often peaks above full scale (drums on loud masters most of all), so each file holds the stem divided by
`max(1.01 x its peak, 1)`. The manifest keeps the divisors; multiply by them to get back what the model produced:

```json
{
  "formatVersion": 1,
  "model": "htdemucs",
  "decoder": "ffmpeg",
  "sampleRate": 44100,
  "sampleCount": 9261000,
  "divisors": { "drums": 1.51, "vocals": 1, "bass": 1, "other": 1.02 }
}
```

`sampleCount` is samples per channel. A set is written as `.part` files and renamed only when all of it is there, the manifest last, so an
older set stays usable until then and a set without a manifest is never a complete new one. The app reads the files through
`StemDecoder` only, and separates a set without a manifest again.

`--ffmpeg PATH` names the ffmpeg that decodes the track. Sholto passes the one its decks use, so that both start at the same sample.
