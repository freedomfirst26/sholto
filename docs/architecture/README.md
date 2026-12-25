# Architecture

Sholto is a 2-deck DJ application. The interfaces and the core never reference each other. Everything crosses the **Data bus**, and the **Host** wires it all once at startup.

## 100k feet

![Sholto at 100k feet](layers-100k.svg)

Orange marks the two hardware paths: MIDI in from the FLX4, and audio out from the real-time thread.

## 10k feet

![Sholto at 10k feet: every project and its references](layers-10k.svg)

The `src/` and `tools/` projects as boxes, with their project references as arrows. The optional MCP adapter (`Interface.Mcp`) and its bridge (`McpBridge`) are not drawn, and neither is `Music`, so the drawing's project count is three short.

## The layers

| Layer | Projects |
|---|---|
| [Interface adapters](interface-adapters.md) | `Interface.MainUI`, `Interface.Keyboard`, `Interface.Controller`, `Interface.Controller.Mappings`, `Interface.Faceplate`, `Interface.Faceplate.Devices`, `Interface.Mcp` |
| [Data bus](data-bus.md) | `Data` |
| [Shared music rules](music-rules.md) | `Music` |
| [Application core](application-core.md) | `App`, `App.Library`, `App.Settings` |
| [Audio engine](audio-engine.md) | `App.Audio`, `App.Dsp` |
| [Analysis](analysis.md) | `App.Analysis`, `App.BeatTracking` |
| [Storage](storage.md) | `App.Storage` |
| [External processes](external-processes.md) | `App.ExternalTools`, `App.GpuPack`, `StemWorker` |
| [Host (composition root)](host.md) | `Host` |
| Installer | `Setup` (the exe `sholto-setup`), `App.Setup` |
| MCP bridge | `McpBridge` (the exe `sholto-mcp`) |
| [Dev tools](dev-tools.md) | `Interface.Bench`, `Interface.MainUI.Harness` |

- [Interface adapters](interface-adapters.md): What the DJ touches: the window, the DDJ-FLX4 and the keyboard, plus the optional MCP adapter for Claude Code. These projects only send Commands and Queries and listen for Events on the bus. They never call the core directly.
- [Data bus](data-bus.md): The one in-process bus that every interface and the core talk through. It carries three message kinds: Commands in, Queries in with a typed answer, Events out. It references nothing.
- [Shared music rules](music-rules.md): Bars, beats, seconds and key distance: the pure arithmetic both the interfaces and the core use. No state, and it references nothing.
- [Application core](application-core.md): The headless core that handles Commands on the UI thread. It owns the two decks, the mixer, the library session and search, and publishes Events back. It uses no UI toolkit.
- [Audio engine](audio-engine.md): Decoding, decks, effects and mixing. The mix runs on its own real-time audio thread. It also holds the DSP primitives shared with analysis.
- [Analysis](analysis.md): Beats, key, waveform peaks and song sections for a track, plus the scheduling that keeps this work off the audio thread.
- [Storage](storage.md): The SQLite library behind EF Core: analysis cache, settings, crates, markers and tags.
- [External processes](external-processes.md): Work that runs outside the main process: the stem worker, ffmpeg and the PipeWire tools. `Sholto.App.ExternalTools` starts the stem worker; the audio engine starts ffmpeg and the PipeWire tools itself.
- [Host (composition root)](host.md): The only place that knows every layer. It builds and wires every layer once, at startup.
- Installer: `sholto-setup`, a separate program. `App.Setup` holds its steps (apt packages, the GPU pack, the app-menu entry, releases) and `Setup` is its command line and composition root. Sholto itself never calls it.
- MCP bridge: `sholto-mcp`, a separate program in the release archive that Claude Code starts. It relays MCP tool calls to the socket `Interface.Mcp` listens on. It references no Sholto project. See [Driving Sholto from Claude Code](../developers.md#driving-sholto-from-claude-code-mcp).
- [Dev tools](dev-tools.md): Dev-only projects that are not shipped. Bench is a headless interface; the Harness drives the real window with no screen.

Hardware and the OS (the DDJ-FLX4 over USB MIDI, the sound card through PipeWire, the NVIDIA GPU, the disk) are not projects. They sit under the layers.

## Dependency rules

- `Sholto.Data` references nothing, and neither does `Sholto.Music`.
- Any project except `Sholto.Data` may reference `Sholto.Music`.
- Interface adapters reference `Sholto.Data`, `Sholto.Music` and each other, never `Sholto.App.*`.
- App projects (`Sholto.App.*`) reference `Sholto.Data`, `Sholto.Music` and each other, never Avalonia and never `Sholto.Interface.*`.
- Of the shipped projects, only `Sholto.Host` references both App and Interface projects.
- Dev tools may reference more, and are not shipped.

Tests in `tests/Sholto.Architecture.Tests` enforce these:

| Test class | Rule |
|---|---|
| `DataLayerTests` | `Sholto.Data` references no other Sholto assembly |
| `DataThinLayerTests` | `Sholto.Data` holds only records, enums, interfaces and const-only classes (short allowlist) |
| `MusicLayerTests` | `Sholto.Music` references nothing but the runtime and holds no state: only const classes and read-only structs of numbers |
| `HeadlessCoreTests` | every `Sholto.App*` assembly references no Avalonia and no `Sholto.Interface.*` |
| `InterfaceLayerTests` | `Sholto.Interface.*` reference no `Sholto.App.*`, and inside Sholto only `Data`, `Music` and each other; Controller, Controller.Mappings and Mcp reference no Avalonia; Bench references no Avalonia, no MainUI, no Host |
| `MessageKindTests` | every Command, Query and Event is a readonly record struct in `Sholto.Data` |
| `AppThreadTests` | `Sholto.App` takes no locks, apart from the few classes it lists |

The same project also checks the code conventions and that these documents name only what exists; each failure says what to do. Not enforced by a test: the order between App projects (for example Storage to Analysis) and Keyboard's use of Avalonia.

## Runtime flows

- **A. Controller to audio.** MIDI from the FLX4 becomes a Command on the bus, reaches a deck, and is heard through the real-time audio thread.

  ![Flow A: controller MIDI to a deck to the audio thread](flow-a-controller-to-audio.svg)

- **B. Library scan to storage.** Tags are read into rows; when the DJ analyses the Track List, the work runs on idle-priority background threads and is stored in SQLite.

  ![Flow B: library scan to analysis to storage](flow-b-library-to-storage.svg)

- **C. Stem separation.** A separate worker process, started by `Sholto.App.ExternalTools`.

  ![Flow C: stem separation in a separate worker process](flow-c-stem-separation.svg)

Brackets under each flow show which thread or process does the work. Orange is the real-time audio thread or the separate worker process.

Each layer page lists the flows that pass through it.

## Threads

- **UI thread:** the one app thread. The bus runs here, and the core assumes a single thread: only the few classes that share something with a background thread take a lock (`AppThreadTests` lists them). It is lent to the App through `IAppThread` and `IFrameClock`, which MainUI implements over the Avalonia dispatcher.
- **Real-time audio thread:** mixes decks. Promoted through rtkit. Stays on its own thread.
- **`sholto-bg-N` threads:** analysis, at idle priority. A Track List analysis starts no new song while a deck plays. Beat tracking for a deck load runs on the shared thread pool instead, because the DJ is waiting for it.
- **Controller reader task:** reads raw MIDI and posts onto the UI thread.
- **`sholto-stems` process:** stem separation.
- **Thread pool, for the MCP socket:** only with the AI assistant switch on. It reads and writes the socket; the tool calls themselves run on the UI thread.
- **`sholto-mcp` process:** the MCP bridge, started by Claude Code, not by Sholto.

## The composition root

`Sholto.Host` is the exe (assembly `Sholto`) and the only shipped project that references both the App and the Interface projects: 19 of the 23 other `src` projects, all but `App.GpuPack`, `App.Setup` and `Music`, which reach it through others, and `McpBridge`, which it must not reference: Claude Code keeps the bridge running, and a running program in the Host's build folder would hold files there and leave builds stale. `Program` starts Avalonia, `SholtoStartup` builds the services once the UI is up, and `AppStackFactory` and the `*StackFactory`s build the controller, input, analysis, external-tool, database and core stacks and hand each its collaborators. Nothing else constructs the object graph. `SholtoOptions` registers every options class. `SholtoStartup.InitializeServices` starts `AppStack.AssistantAccess`, which owns the MCP adapter and opens it when the AI assistant switch is on. The Host's references to `Sholto.StemWorker` and `Sholto.Setup` are for build order only and are dropped when publishing, so both programs are built beside the exe. See [Host](host.md).

## Known layering exceptions

None of these is a lower layer referencing the UI.

| Reference | Page |
|---|---|
| `Audio` to `Analysis` | [Audio engine](audio-engine.md) |
| `Interface.Keyboard` to Avalonia | [Interface adapters](interface-adapters.md) |
| `MainUI` to its sibling adapters | [Interface adapters](interface-adapters.md) |
| `Host` to `StemWorker` and `Setup` (build order) | [Host](host.md) |
| `MainUI.Harness` to `Host` | [Dev tools](dev-tools.md) |

No test project exists for `Dsp`, `Settings`, `Controller.Mappings`, `Faceplate.Devices` or `MainUI.Harness` on its own. `Controller.Tests` covers the mappings, `Faceplate.Tests` the device layouts, and `App.Setup.Tests` covers `Setup`.
