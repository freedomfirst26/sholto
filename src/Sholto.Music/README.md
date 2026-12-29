# Sholto.Music

Music rules that more than one layer needs, written once: `CommonTime` (four beats in a bar), `BarGrid` (bars to track seconds and back), `BeatRate` (beats to seconds and back at a BPM) and `CamelotPosition` (steps apart on the Camelot wheel).

A rule belongs here only when two layers already use it and it is pure: values in, values out, no state, no settings, no signal processing.

- **Depends on:** nothing.
- **Runs on:** the caller's thread. Nothing allocates.
- **Layer:** [Shared music rules](../../docs/architecture/music-rules.md), part of the [architecture overview](../../docs/architecture/README.md).
