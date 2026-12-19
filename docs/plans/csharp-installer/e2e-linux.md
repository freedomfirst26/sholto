# sholto-setup end to end on Linux (cloud box)

Task 13's Linux half, run in a cloud container instead of the maintainer's desktop: the linux-x64 release layout built exactly
as `.github/workflows/release.yml` builds it, served from a local fake GitHub, installed from a clean `HOME`.

## Setup

- Base: `origin/develop` at 18f35ab, branch `claude/sholto-linux-e2e-test-qlhvj6`. Ubuntu 24.04.5, running as root (so
  `sudo` asks nothing), no NVIDIA driver, no display, no `/dev/tty` (the `curl | bash` no-terminal path).
- Publish: the three `dotnet publish` lines of release.yml (Sholto, sholto-stems, sholto-setup, `-c Release -r linux-x64`
  self-contained single file), `models/` with the beat model and its licence, README/LICENSE/NOTICE/TRADEMARKS/
  THIRD-PARTY-NOTICES, `docs/license.md`, `sholto.png`, `*.pdb` removed, `tar -C dist -czf`. Sizes: archive 412 MB
  (431,768,095 bytes), `sholto-setup` 38 MB, `Sholto` 105 MB, `sholto-stems` 384 MB.
- Fake GitHub: `python3 -m http.server` on 127.0.0.1:8765 serving `releases/latest`, `releases/tags/<tag>` (the JSON
  shape of GitHub's API: `tag_name`, `assets[].name`, `assets[].browser_download_url`) and two archives, `v1.0.0` and
  `v1.1.0` (the same build plus a file `NEW-IN-1.1.txt`).
- Test switches added on this branch (there was none): `SHOLTO_SETUP_URL` in get-sholto.sh (where to fetch sholto-setup;
  `file://` works) and `SHOLTO_RELEASES_API` in sholto-setup (the releases endpoint). Both default to GitHub.
- `HOME=<scratch>/home` (empty), `XDG_CACHE_HOME`/`XDG_DATA_HOME` empty. ffmpeg removed first
  (`apt-get remove ffmpeg`) so the installer has to bring it back.

## Results

| # | Command | Expected | Actual | Result |
|---|---|---|---|---|
| 1 | `SHOLTO_SETUP_URL=file://…/sholto-setup-linux-x64 SHOLTO_RELEASES_API=http://127.0.0.1:8765/releases bash get-sholto.sh --no-run` (no tty, ffmpeg absent) | sholto-setup lands in `~/.cache/sholto` and runs `install --yes --no-run`; release unpacked into `~/sholto`; apt installs ffmpeg; `libpulse.so` link; GPU pack skipped (no driver); `.desktop` written; `.version` = tag; exit 0 | Exactly that, in 7 s: `✓ ffmpeg + runtime libraries`, `✓ libpulse.so`, `✓ ffmpeg (/usr/bin/ffmpeg)`, `· No NVIDIA GPU driver found — stems will be separated on the CPU (the GPU pack is optional).`, `✓ done`. `~/sholto` holds Sholto, sholto-setup, sholto-stems (all +x), models/, docs/, sholto.png, the notices, `.version` = `v1.0.0`. `~/.local/share/applications/sholto.desktop` has Exec/Path/Icon pointing into `~/sholto`. Exit 0 | PASS |
