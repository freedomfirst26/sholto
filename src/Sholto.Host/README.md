# Sholto.Host

The exe (assembly `Sholto`) and composition root: `Program`, `SholtoStartup`, `AppStackFactory` and the `*StackFactory`s, `SholtoOptions`, crash logging.

Logs live in the data folder's `logs` directory (`~/.local/share/sholto/logs`): `crash-<date>.log` holds crash entries, and `sholto-<date>.log` holds every `[Tag]` line the app prints, UTC-stamped, one file per UTC day, the last 14 days kept (`LogFileOptions`). `#1234` after the time is the process that wrote the line, since two running copies share the file.

A fatal runtime error (an access violation, a stack overflow) reaches no exception handler: the runtime prints it to stderr and aborts. So `Main` first points file descriptor 2 at `errors-<start>-<process>.log` (`RunErrorCapture`), locked for the life of the process, and a `tail` copies it to the terminal when there is one. A normal close renames it to `….closed.log`. The next start (`LastRunRecovery`) turns a fatal error in an unlocked file into a `crash-<date>.log` entry with that run's version and last log lines, then deletes the file. A crash inside a native library with no managed frame (a plain SIGSEGV) prints nothing, so it leaves only a line in the log that the run did not close normally.

| Folder | Holds |
|---|---|
| (root) | Entry point and top-level composition: `Program`, `SholtoStartup`, `SholtoStack`, `SholtoStackFactory` |
| `Configuration/` | `SholtoOptions`, the per-area options factories and the settings-backed stores |
| `Crash/` | Crash log writing and its sources, the error output kept for each run and what the next start makes of it |
| `Logging/` | The daily log file, its retention and the console tee |
| `Platform/` | Process statistics |
| `Stacks/` | `AppStackFactory` and the other `*StackFactory`s, `LiveEntities` |

- **Depends on:** all 17 other src projects (StemWorker only outside publish).
- **Runs on:** Starts on the main thread, then builds services on the UI thread once Avalonia is set up.
- **Layer:** [Host (composition root)](../../docs/architecture/host.md), part of the [architecture overview](../../docs/architecture/README.md).
