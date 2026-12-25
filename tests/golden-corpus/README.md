# Golden corpus

Shared inputs for proving that two sound engines behave the same.

- `scripts/*.json`: scenario scripts, engine orders with renders between them. Format:
  `docs/plans/rust-engine/frozen/script-format.md`; shape: `scripts/script.schema.json`. No audio files: every track is
  generated from a name and a seed.
- `song/song.json`: a few minutes of real music on two decks, in the same format. `song/make_song.py` builds its WAV files
  (into `song/build/`, not committed) from the CC0 loops in `song/loops/`. Its stems are stand-ins (filtered bands), not
  real stem separation.
- `tools/`: the comparison and the clips to listen to, run by the `same-sound` job of `ci.yml`
  (`gh workflow run ci.yml --ref <branch> -f same_sound=true`).

Every script is checked against the schema by `tests/Sholto.App.Audio.Tests/Characterisation/ScriptCorpusTests.cs`.
When you add a case, add its file name to the list in that test.
