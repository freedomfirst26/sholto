# Golden corpus

Shared inputs that hold the sound engine to the sound it is meant to make.

- `scripts/*.json`: scenario scripts, engine orders with renders between them. Format:
  `docs/rust-engine/script-format.md`; shape: `scripts/script.schema.json`. No audio files: every track is
  generated from a name and a seed.
- `song/song.json`: a few minutes of real music on two decks, in the same format. `song/make_song.py` builds its WAV files
  (into `song/build/`, not committed) from the CC0 loops in `song/loops/`. Its stems are stand-ins (filtered bands), not
  real stem separation.
- `reference.sha256`: fingerprints of what the C# engine, which the Rust one replaced, rendered for every script and the
  song. `reference-commit`: the last commit with both engines.
- `vectors.zip`: the C# engine's output unit by unit, for the tests under `native/` (unpack into `vectors/`).
- `fixtures/`: recorded scenarios the engine's tests compare with.
- `tools/`: the checks and the clips to listen to, run by the `same-sound` job of `ci.yml`. It builds the engine at
  `reference-commit`, checks its renders against the fingerprints, then compares today's engine with it. A change of
  sound that is meant updates `reference-commit` and `reference.sha256` in the same PR, and says so in the changelog.

Every script is checked against the schema by `tests/Sholto.App.Audio.Tests/Characterisation/ScriptCorpusTests.cs`.
When you add a case, add its file name to the list in that test.
