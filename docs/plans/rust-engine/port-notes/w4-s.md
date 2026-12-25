# W4-S: the comparison, prepared

Nothing here has been run as a comparison. See amendments 45 and 49.

## Choices

- **State files are compared byte for byte, at both levels.** `script-format.md` lets peaks differ by 1e-4 at level
  `maths`; the job is stricter, as its brief asked. The table names the field that differs, so a row that fails on
  `peak` alone, by less than 1e-4, is within the format.
- **The song is level `maths`** (it uses the filter, crush and the sweep). The job fails on it if a sample is further
  apart than 1e-4 or a state byte differs; the table per 5-second window is printed either way.
- **`wav` source:** 16-bit PCM, stereo, 48 kHz, each integer divided by 32768; its own parser on each side
  (`sources.rs`, `ScriptWavReader.cs`). Added to the schema and the format page, marked as an addition.
- **Stems in the song are stand-ins:** four filtered bands of the same track, made by `make_song.py`.
- **The loops are committed mono** (4.8 MB); the generator makes the two channels differ with short delays.
- **The song is 172 seconds.** Deck 0 runs off the end of its track in the last seconds, on purpose.
- The job runs only on `workflow_dispatch` with `same_sound=true`. It installs numpy 2.5.3 in a venv of its own.

## Running it

    gh workflow run ci.yml --repo freedomfirst26/sholto --ref <branch> -f same_sound=true -f build_only=true

The tables are in the run's summary and the `same-sound` job's log. Artifacts: `same-sound-clips` (WAV and m4a of each
engine, master and headphones, the amplified difference, `amplification.txt`) and `same-sound-renders`.

## Without CI

The C# player can be built without NuGet against the DLLs of an existing build of Sholto
(`tests/golden-corpus/tools/local_csharp_render.sh`; tried with `scratch.json` only, which rendered). For the song:

    python3 tests/golden-corpus/song/make_song.py
    tests/golden-corpus/tools/local_csharp_render.sh <dll folder> <libminiaudio.so> /tmp/cs tests/golden-corpus/song/song.json
    mkdir -p /tmp/rs
    cargo run --release --manifest-path native/Cargo.toml -p sholto-engine-cli -- play tests/golden-corpus/song/song.json --out /tmp/rs/song.wav
    python3 tests/golden-corpus/tools/same_sound.py song tests/golden-corpus/song/song.json /tmp/cs /tmp/rs
    python3 tests/golden-corpus/tools/make_clips.py tests/golden-corpus/song/song.json /tmp/cs/song.f32 /tmp/rs/song.f32 --out /tmp/clips

`same_sound.py` and `make_clips.py` need numpy. A local run uses this machine's maths library and third-party DLLs from
an earlier build, so CI is the reference.
