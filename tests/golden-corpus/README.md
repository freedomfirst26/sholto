# Golden corpus

Shared inputs for proving that two sound engines behave the same.

- `scripts/*.json`: scenario scripts, engine orders with renders between them. Format:
  `docs/plans/rust-engine/frozen/script-format.md`; shape: `scripts/script.schema.json`. No audio files: every track is
  generated from a name and a seed.

Every script is checked against the schema by `tests/Sholto.App.Audio.Tests/Characterisation/ScriptCorpusTests.cs`.
When you add a case, add its file name to the list in that test.
