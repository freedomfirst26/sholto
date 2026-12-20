# BLOCKED — Beat FX T5 (keyboard + on-screen strip)

- `pictures/beat-fx.webp` shows the strip in its start-up state (Echo, 1/2, level 0.5, 1&2, off), not the scenario's
  Reverb / on / 0.7. The `beat-fx` scenario in `DocScreenshots/scenarios.py` sends F, R, =, = as keyboard commands, but
  when this was captured the App's Beat FX unit (T3) and its Host wiring (T6) were not in `develop`, so nothing answered
  the commands. Once T3 and T6 have merged, re-run
  `bash tools/Sholto.Interface.MainUI.Harness/DocScreenshots/capture.sh` and commit the new `pictures/beat-fx.webp`.
- `CHANGELOG.md` and `docs/` (keyboard table) were left to T7, which owns them in the plan, to avoid a duplicate entry.
