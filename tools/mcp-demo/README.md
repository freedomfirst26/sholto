# mcp-demo

Drives a running Sholto over its MCP socket, without Claude: a quick check that the whole path works on a real desktop.

```bash
python3 tools/mcp-demo/demo.py "<part of a track title>"
```

- **What it does:** finds the track, loads it on deck 2, sets a hot cue at its first drop (bar 32 when it has none) on the first free pad, starts deck 2 from the first bar and walks the crossfader across to it. It prints one line per step and stops at the first error. The hot cue stays in the library: delete it afterwards if you do not want it.
- **What it needs:** Python 3 (standard library only), and Sholto running with `"Features": { "Mcp": true }` in `~/.config/sholto/settings.json`.
- **Safety:** it does not start (exit code 2) while either deck is playing.
