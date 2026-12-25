# Trying the Rust sound engine on the maintainer's PC

About 40 minutes, plus one long set whenever it suits. Nothing here changes the released Sholto or its settings, except the switch in step 4, which you can turn off again.

## Get it running (10 minutes)

1. In a separate copy of the project, so that your own checkout stays as it is:
   ```bash
   git fetch origin
   git worktree add ../sholto-rust origin/feat/rust-engine
   cd ../sholto-rust
   ```
2. Rust is needed once: `rustup` from your package manager or rustup.rs. Then:
   ```bash
   just native
   ```
3. Close any other Sholto, plug in the DDJ-FLX4 and start:
   ```bash
   SHOLTO_AUDIO_ENGINE=native just run
   ```
4. Open Settings. **Rust sound engine (experimental)** should say it is what is playing now. If it says the C# engine is playing, stop and send the log: the reason is in it.

## Does it sound and feel the same? (15 minutes)

5. Play one song you know well. Move every EQ knob, the filter, each pad effect, a loop, key lock and the stems.
6. Scratch, slow and fast, and let a backspin run out.
7. Headphones: cue one deck while the other plays, and turn the MIX knob. The cue must not leak into the speakers.
8. Unplug the controller while a song plays, and plug it in again. Note what happens.
9. The same mix on each engine, by itself, so you can just listen:
   ```bash
   python3 tools/mcp-demo/two_deck_mix.py "<first song>" "<second song>"
   ```
   Close Sholto, start it with plain `just run`, and run the line again. Can you tell them apart?

## Can the delay come down? (10 minutes)

10. This is what could feel better than today. Each line is a shorter delay; scratch for a few minutes in each, and note the first one that crackles:
    ```bash
    SHOLTO_AUDIO_ENGINE=native SHOLTO_AUDIO_PERIOD_MS=10 just run
    SHOLTO_AUDIO_ENGINE=native SHOLTO_AUDIO_PERIOD_MS=6 just run
    ```
    Then `SHOLTO_AUDIO_PERIOD_MS=10 just run` without the first part, to compare with the C# engine. Not below 6 yet: see `tests/golden-corpus/results/oddities.md`.

## The long one

11. Play a real set of an hour or more on it.

## Send back

- The last `[AudioTiming]` line of each run.
- Any click, crackle or silence: which step, and what you had just done.
- Settings ▸ Save a problem report, if anything broke.
- One sentence: would you play out with it?

To go back, close it and start Sholto the usual way. `git worktree remove ../sholto-rust` deletes the copy.
