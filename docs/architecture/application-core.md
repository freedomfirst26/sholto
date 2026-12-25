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

- `Sholto.App` references Data, Music, App.Analysis, App.Audio, App.Dsp, App.ExternalTools, App.Library, App.Settings, App.Storage.
- `Sholto.App.Library` references Data (plus the z440.atl.core package).
- `Sholto.App.Settings` references nothing.

## Threads and processes

The main process, the UI thread.

- `Sholto.App`: The UI thread, lent through `IAppThread`. It takes no locks, except in the few classes that share something with a background thread (`AppThreadTests` lists them).
- `Sholto.App.Library`: Called from the UI thread; `TrackScanner` reads the files on the thread pool.
- `Sholto.App.Settings`: Whichever thread calls it.

## Runtime flows

Flows A (controller to audio), B (library scan to storage) and C (stem separation) are summarised in the [overview](README.md#runtime-flows).

- **A.** The Command handler calls `DeckSession`, which drives `Deck` and `DeckMixer` in the audio engine.
- **B.** `TrackScanner` (App.Library) reads tags; `LibrarySession` turns `LibraryCatalog` rows into Events for the UI; `AnalyzeTrackList` is handled by `TrackListAnalysisHandler`, which starts `BatchAnalyzer` through `LibraryAnalysisRunner` (one library analysis at a time, whoever asks).
- **C.** `TrackLoader` starts a deck load through `DeckSession`; the deck's `TrackAnalysisRun` (App.Audio) then runs `StemAnalysisStage`.
- **A queued transition, with or without a set list.** There is one engine, `TransitionConductor`, and only the DJ's `QueueTransition` starts it.
  1. `SetPlayer` (only with `Features.SetLists` on) follows the decks, frame by frame, and leaves the next planned join in `PlannedJoins`: bars, length and stems.
  2. `QueueTransition` reaches the conductor. It asks `PlannedJoins` for a join into that deck; `TransitionPlanFactory` plans on the join's bars, or on the next phrase line when there is none or its bar has passed. The join's length and stems become the starting settings in `TransitionSettingsStore`.
  3. From there it is the same transition: pre-roll, IN, `TransitionStems`, OUT. `AutoLength` is the one rule for the Auto length, used for the decks (`TransitionLengths`) and for songs on no deck (`JoinLengths`).
  4. The conductor publishes `TransitionChanged`; `SetPlayer` listens to it for its own `SetPlayChanged`, so there is one countdown.
  5. When the DJ stops the outgoing deck, `SetPlayer` moves on, and `TempoSettle` eases the new song back to its own tempo if the conductor had matched it and the DJ has not changed it since.
  No part of this writes a volume, crossfader, EQ or filter.

## Known layering exceptions

- `Sholto.App.Settings` has no test project.
