# Shared music rules

Part of the [architecture overview](README.md).

Music arithmetic that both sides of the bus need, written once. An interface may not reference the core, and the bus holds no logic, so before this project each side kept its own copy of rules such as "which bar is this second in".

## Projects

| Project | Owns |
|---|---|
| [`Sholto.Music`](../../src/Sholto.Music/README.md) | `CommonTime` (four beats in a bar), `BarGrid` (bars to track seconds and back), `BeatRate` (beats to seconds and back at a BPM), `CamelotPosition` (steps apart on the Camelot wheel). |

## Project references

- `Sholto.Music` references nothing.
- App, App.Analysis, App.Audio, Interface.MainUI, Interface.Mcp and the Bench reference it.
- `Sholto.Data` does not: the bus references nothing. `ToggleBeatLoop` therefore keeps its own four beats in a bar, and a test in `Sholto.Music.Tests` holds the two together.

## What belongs here

- A rule goes in only when two layers already use it, and only when every copy gives the same answer.
- Values in, values out. No state, settings, folders, signal processing or audio-thread code.
- It is not a way round the bus. A fact the core owns (a deck's tempo, its running loop) still reaches the interfaces as an Event.

Kept apart on purpose:

- **Which keys count as a mix.** `Key.Compatibility` accepts the diagonal (8B to 9A) and the Glance `FitScorer` does not. They share only the distance.
- **Beats in a bar of a known song.** The analysis can find 3. Code with a `Beatgrid` uses its `BeatsPerBar`; `CommonTime` is for code that is not told.
- **What to show without a grid.** Bar 0, nothing, or a time: each caller decides, after asking `BarGrid.HasGrid`.

## Threads and processes

Pure functions on the caller's thread. Nothing allocates.
