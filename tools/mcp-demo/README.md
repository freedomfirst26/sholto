# mcp-demo

Drives a running Sholto over its MCP socket, without Claude: a quick check that the whole path works on a real desktop.

```bash
python3 tools/mcp-demo/demo.py "<part of a track title>"
```

- **What it does:** finds the track, loads it on deck 2, sets a hot cue at its first drop (bar 32 when it has none) on the first free pad, starts deck 2 from the first bar and walks the crossfader across to it. It prints one line per step and stops at the first error. The hot cue stays in the library: delete it afterwards if you do not want it.
- **What it needs:** Python 3 (standard library only), and Sholto running with AI assistant on in Settings ▸ Settings….
- **Safety:** it does not start (exit code 2) while either deck is playing.

## The same mix twice

```bash
python3 tools/mcp-demo/two_deck_mix.py "<first song>" "<second song>"
```

Plays one fixed two-minute mix of two songs: EQ, filter, a loop, the stems, then a crossfade. Run it once on each sound engine and listen for a difference. The moves are the same each time but land a few milliseconds apart, so it is for the ear; the exact comparison is `tests/golden-corpus`. It does not start while a deck is playing, and leaves nothing in the library.
