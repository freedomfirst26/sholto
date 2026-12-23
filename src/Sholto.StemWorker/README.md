# Sholto.StemWorker

The `sholto-stems` executable: htdemucs stem separation through ONNX Runtime.

- **Depends on:** nothing (an exe with no project references; Host references it for build order only).
- **Runs on:** Its own process. CUDA when the optional GPU pack is installed, CPU otherwise.
- **Layer:** [External processes](../../docs/architecture/external-processes.md), part of the [architecture overview](../../docs/architecture/README.md).

## Output

One folder per track, `<out>/htdemucs/`: `drums`, `bass`, `other` and `vocals` as 16-bit 44.1 kHz stereo WAV, and `stems.json`.

16-bit files cannot hold a stem that peaks above full scale, which is usual for the drums of a loud master. Such a stem is
divided by `1.01 * peak` before it is written, and the divisor goes in the manifest; every reader multiplies by it again.
Read without it, that stem is too quiet against the track.

```json
{
  "version": 1,
  "model": "htdemucs",
  "sampleRate": 44100,
  "samples": 9261000,
  "decoder": "ffmpeg -vn -f f32le -ac 2 -ar 44100",
  "divisors": { "drums": 1.515, "bass": 1, "other": 1.05, "vocals": 1 }
}
```

All files are written beside the old ones under a `.part` name and moved into place when all are complete, the manifest last, so
a run that fails leaves an earlier set as it was. A folder without a readable manifest of this version is an old set: the app
separates that track again on its next load (`StemSetManifestReader` in `Sholto.App.Analysis`). The app has its own copy of the
format, since the two share no code; change `version` in both when it changes.

## Input

ffmpeg decodes the track. `--ffmpeg PATH` says which one; the app passes the ffmpeg its decks use, so that stems and track start on
the same sample. Without the switch, `ffmpeg` on the `PATH` is used.
