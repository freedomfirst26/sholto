# Application core

Part of the [architecture overview](README.md).

The headless core that handles Commands on the UI thread. It owns the two decks, the mixer, the library session and search, and publishes Events back. It uses no UI toolkit.

## Projects

| Project | Owns |
|---|---|
| [`Sholto.App`](../../src/Sholto.App/README.md) | The headless core: decks (`DeckSession`), command handlers, mixer, library session, Glance search, cue routing, lifecycle. The only source of truth for domain state. |
| [`Sholto.App.Library`](../../src/Sholto.App.Library/README.md) | Library and file metadata: `TrackScanner` (tags via ATL), search, and the catalog, crate, marker and tag types. |
| [`Sholto.App.Settings`](../../src/Sholto.App.Settings/README.md) | Settings store interface and keys (`ISettingsStore`, `SettingsKeys`). Implemented in Storage. |

## Project references

- `Sholto.App` references Data, App.Analysis, App.Audio, App.Dsp, App.ExternalTools, App.Library, App.Settings, App.Storage.
- `Sholto.App.Library` references Data (plus the z440.atl.core package).
- `Sholto.App.Settings` references nothing.

## Threads and processes

The main process, the UI thread.

- `Sholto.App`: The UI thread, lent through `IAppThread`. It takes no locks.
- `Sholto.App.Library`: Called from the UI thread; `TrackScanner` reads the files on the thread pool.
- `Sholto.App.Settings`: Whichever thread calls it.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **A.** The Command handler calls `DeckSession`, which drives `Deck` and `DeckMixer` in the audio engine.
- **B.** `TrackScanner` (App.Library) reads tags; `LibrarySession` turns `LibraryCatalog` rows into Events for the UI; `AnalyzeTrackList` is handled by `TrackListAnalysisHandler`, which starts `BatchAnalyzer` through `LibraryAnalysisRunner` (one library analysis at a time, whoever asks).
- **C.** `TrackLoader` starts a deck load through `DeckSession`; the deck's `TrackAnalysisRun` (App.Audio) then runs `StemAnalysisStage`.

## Known layering exceptions

- `Sholto.App.Settings` has no test project.
