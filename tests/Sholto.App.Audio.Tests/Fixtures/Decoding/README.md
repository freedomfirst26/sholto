# Decode golden fixtures

One second of the CC0 drum loop in `tests/golden-corpus/song/loops/dnb-a.wav`, encoded to the formats the
in-process decoders read: MP3 (NLayer) and WAV/AIFF (NAudio's managed readers and resampler). These decoders are
the fallback order in `AudioDecoderFactory` when ffmpeg is missing or rejects a file.

- `decode-golden.json`: what the in-process decoders produced for each fixture when the file was captured —
  sample count, peak, RMS, RMS per quarter second, and sparse raw samples. `DecodeGoldenTests` compares today's
  decode against it.
- After a dependency bump that changes the decode on purpose (or after adding a fixture), re-capture it and commit
  the new numbers with the change, and say so in the changelog:

  ```
  SHOLTO_UPDATE_DECODE_GOLDEN=1 dotnet test --project tests/Sholto.App.Audio.Tests -c Release --filter-class "*DecodeGoldenTests"
  ```

- `make_fixtures.sh` rebuilds the audio files (needs ffmpeg with libmp3lame). If the files change, re-capture the
  golden file too.
