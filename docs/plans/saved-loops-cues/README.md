# Saved loops, memory cues and manual loop in/out

Gap #4 of the feature review: every rival has these; Sholto's loops vanish on unload and come only in fixed beat lengths.

![Deck with memory cues, saved loops and the memory panel](deck-memory.svg)

![DDJ-FLX4 loop section](flx4-loop-section.svg)

The plan for builders is [plan.md](plan.md). Pictures: [deck-memory.svg](deck-memory.svg), [flx4-loop-section.svg](flx4-loop-section.svg).

## Decisions

| # | Topic | Decision | Why |
|---|---|---|---|
| 1 | LOOP IN / OUT | IN sets, OUT engages | CDJ / rekordbox habit |
| 2 | Quantize | Snap to nearest beat, option on | Same as hot cues today |
| 3 | OUT behind playhead | Jump back one loop length | Loop must still wrap |
| 4 | IN / OUT while looping | Move that edge to the playhead | Mixxx and CDJ do this |
| 5 | Shift + IN / OUT | IN / OUT ADJUST: jog moves edge | Hardware labels say so |
| 6 | Shift + 4 BEAT/EXIT | RELOOP last loop | Most-wanted manual-loop move |
| 7 | CUE/LOOP CALL ◀ ▶ | Looping: ½× 2×; else call points | rekordbox's own split |
| 8 | Shift + ◀ / ▶ | DELETE / MEMORY | Hardware labels say so |
| 9 | Memory cues | Unlimited, 8 colours, named | Task asked unlimited |
| 10 | Saved loops | Same list as cues | rekordbox memory list |
| 11 | Active loop | One per track, engages on arrival | rekordbox behaviour |
| 12 | Storage | Markers table, seconds | Rows already exist |
| 13 | Grid nudge | Positions follow their nearest beat | Fixes stay on the kick |
| 14 | Hot cues + cue point | Follow the grid too | One rule for every mark |
| 15 | Hot cues on screen | Coloured, numbered | Today they look like markers |
| 16 | Keyboard | I O L [ ] M Backspace | T and K left for others |
| 17 | Screen editing | Panel over the disc + drag | Same pattern as tune editor |
| 18 | Old M markers | Kept, shown red | No user data lost |

Detail for each row: the Decisions section of [plan.md](plan.md#decisions-what-the-builders-build).

## Waves

| Wave | Tasks (run at once) | Needs |
|---|---|---|
| 1 | A1 bus · A2 loop engine · A3 cue colours | — |
| 2 | B1 storage · B2 FLX4 · B3 keyboard · B4 manual loop · B5 drawing | wave 1 |
| 3 | C1 memory cues + saved loops · C2 panel + mouse | wave 2 |
| 4 | D1 grid follow | wave 3 |
| 5 | E1 docs, changelog, pictures | wave 4 |

Each builder: own worktree off `develop`, full suite once before the final push, merges its own PR into `develop`.

## Not in scope

- Loops without stems (the loop engine still needs stems).
- Hot-cue loops (Serato 5 Cue Loops), a global quantize button, rekordbox import of memory cues.
- Removing the dormant `MarkerLink` / `In` / `Out` model.
