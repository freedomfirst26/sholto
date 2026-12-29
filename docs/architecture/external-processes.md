# External processes

Part of the [architecture overview](README.md).

Work that runs outside the main process: the stem worker, ffmpeg and the PipeWire tools. `Sholto.App.ExternalTools` finds ffmpeg and starts the stem worker; `Sholto.App.Audio` starts ffmpeg and the PipeWire tools itself.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.App.ExternalTools`](../../src/Sholto.App.ExternalTools/README.md) | The boundary to subprocesses: finds ffmpeg and `sholto-stems`, runs `sholto-stems`, probes the real-time audio state. |
| `Sholto.App.GpuPack` | The GPU pack pins and `GpuPackFolder`: where the CUDA files live. Shared by the stem worker, the beat tracker and the installer. |
| [`Sholto.StemWorker`](../../src/Sholto.StemWorker/README.md) | The `sholto-stems` executable: htdemucs stem separation through ONNX Runtime. |

## Project references

- `Sholto.App.ExternalTools` references App.Analysis, Data.
- `Sholto.App.GpuPack` references nothing.
- `Sholto.StemWorker` references App.GpuPack (plus ONNX Runtime). Host references it for build order only.

## Threads and processes

`sholto-stems` is a separate process. ffmpeg and the PipeWire tools (`pw-link`, `pw-top`, `pw-dump`, `pactl`), `busctl` (rtkit), `systemd-run`, `chrt` and `ionice` are called as commands. When Sholto is started from a terminal, `Sholto.Host` starts one `tail` that copies the error output file back to it and ends when Sholto does.

- `Sholto.App.ExternalTools`: Called from background tasks; it spawns child processes.
- `Sholto.StemWorker`: Its own process. CUDA when the optional GPU pack is installed, CPU otherwise.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **C.** `StemWorkerTool` and `ExternalToolRunner` start `sholto-stems` through `systemd-run`, `chrt` and `ionice` wrappers (idle CPU and IO class). The worker runs ffmpeg for input, then htdemucs on ONNX (CUDA or CPU), and writes four stem WAVs and `stems.json` (what each stem was divided by to fit 16 bits) to the analysis folder. Progress comes back as tqdm lines on stderr. Success means four non-empty stem files and their `stems.json` exist, not just exit code 0. A newer load on the same deck kills the worker. A Track List analysis covers beats and key only, so it never starts the worker.
