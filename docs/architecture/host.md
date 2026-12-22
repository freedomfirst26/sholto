# Host (composition root)

Part of the [architecture overview](README.md).

The only place that knows every layer. It builds and wires every layer once, at startup.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.Host`](../../src/Sholto.Host/README.md) | The exe (assembly `Sholto`) and composition root: `Program`, `SholtoStartup`, `AppStackFactory` and the `*StackFactory`s, `SholtoOptions`, crash logging and the daily log file (`logs/sholto-<date>.log`, every `[Tag]` line UTC-stamped, 14 days kept). |

## Project references

- `Sholto.Host` references 18 of the 20 other src projects (StemWorker and Setup only outside publish). `App.GpuPack` arrives through BeatTracking, and `App.Setup` through Setup.

## Threads and processes

The main process, at startup.

- `Sholto.Host`: Starts on the main thread, then builds services on the UI thread once Avalonia is set up.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- It builds every object the flows pass through. It takes part in no flow at run time.

## Known layering exceptions

- `Sholto.Host` references `Sholto.StemWorker` and `Sholto.Setup`, which are exes. The references are for build order only and are dropped when publishing.
