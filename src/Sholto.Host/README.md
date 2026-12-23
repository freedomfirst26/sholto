# Sholto.Host

The exe (assembly `Sholto`) and composition root: `Program`, `SholtoStartup`, `AppStackFactory` and the `*StackFactory`s, `SholtoOptions`, crash logging.

Logs live in the data folder's `logs` directory (`~/.local/share/sholto/logs`): `crash-<date>.log` holds crash entries, and `sholto-<date>.log` holds every `[Tag]` line the app prints, UTC-stamped, one file per UTC day, the last 14 days kept (`LogFileOptions`).

| Folder | Holds |
|---|---|
| (root) | Entry point and top-level composition: `Program`, `SholtoStartup`, `SholtoStack`, `SholtoStackFactory` |
| `Configuration/` | `SholtoOptions`, the per-area options factories and the settings-backed stores |
| `Crash/` | Crash log writing and its sources |
| `Logging/` | The daily log file, its retention and the console tee |
| `Platform/` | Process statistics |
| `Stacks/` | `AppStackFactory` and the other `*StackFactory`s, `LiveEntities` |

- **Depends on:** all 17 other src projects (StemWorker only outside publish).
- **Runs on:** Starts on the main thread, then builds services on the UI thread once Avalonia is set up.
- **Layer:** [Host (composition root)](../../docs/architecture/host.md), part of the [architecture overview](../../docs/architecture/README.md).
