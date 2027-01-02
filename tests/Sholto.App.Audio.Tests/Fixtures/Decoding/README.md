# Decode golden fixtures

One second of the CC0 drum loop in `tests/golden-corpus/song/loops/dnb-a.wav`, encoded to every extension
`TrackScanner` accepts: MP3, WAV, AIFF, AIF, FLAC, M4A, AAC and MP4.

- **In-process decoders** (NLayer for MP3, NAudio's managed readers and resampler for WAV/AIFF/AIF — the fallback
  order in `AudioDecoderFactory` when ffmpeg is missing or rejects a file) are compared with saved fingerprints by
  `DecodeGoldenTests`. `decode-golden.json` holds what they produced when it was captured — sample count, peak,
  RMS, RMS per quarter second, and sparse raw samples — for one fixture of each in-process extension.
- **Every format** also goes through the real `AudioDecoderFactory` lineup in `SupportedFormatDecodeTests` (needs
  ffmpeg; skips without it): lossless files must come out sample for sample like the WAV fixture, lossy ones within
  length and loudness tolerances. That test also fails if a supported extension has no fixture.
- After a dependency bump that changes the decode on purpose (or after adding a fixture), re-capture the golden
  file and commit the new numbers with the change, and say so in the changelog:

  ```
  SHOLTO_UPDATE_DECODE_GOLDEN=1 dotnet test --project tests/Sholto.App.Audio.Tests -c Release --filter-class "*DecodeGoldenTests"
  ```

- `make_fixtures.sh` rebuilds the audio files (needs ffmpeg with libmp3lame). If the files change, re-capture the
  golden file too.
