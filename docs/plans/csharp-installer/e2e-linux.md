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
- Below, `~` is `HOME=<scratch>/home` (empty at step 1), `XDG_CACHE_HOME`/`XDG_DATA_HOME` empty. ffmpeg removed first
  (`apt-get remove ffmpeg`) so the installer has to bring it back.

## Results

| # | Command | Expected | Actual | Result |
|---|---|---|---|---|
| 1 | `SHOLTO_SETUP_URL=file://…/sholto-setup-linux-x64 SHOLTO_RELEASES_API=http://127.0.0.1:8765/releases bash get-sholto.sh --no-run` (no tty, ffmpeg absent) | sholto-setup lands in `~/.cache/sholto` and runs `install --yes --no-run`; release unpacked into `~/sholto`; apt installs ffmpeg; `libpulse.so` link; GPU pack skipped (no driver); `.desktop` written; `.version` = tag; exit 0 | Exactly that, in 7 s: `✓ ffmpeg + runtime libraries`, `✓ libpulse.so`, `✓ ffmpeg (/usr/bin/ffmpeg)`, `· No NVIDIA GPU driver found — stems will be separated on the CPU (the GPU pack is optional).`, `✓ done`. `~/sholto` holds Sholto, sholto-setup, sholto-stems (all +x), models/, docs/, sholto.png, the notices, `.version` = `v1.0.0`. `~/.local/share/applications/sholto.desktop` has Exec/Path/Icon pointing into `~/sholto`. Exit 0 | PASS |
| 2 | `~/.cache/sholto/sholto-setup install --yes --no-run` again, same release | "already installed", no download, menu entry rewritten, exit 0 | `· v1.0.0 is already installed in ~/sholto`, `✓ done`, no archive request in the server log, exit 0 | PASS |
| 3 | `latest` → v1.1.0; `my-notes.txt`, `install-deps.sh`, `sholto-deps.sh` put in `~/sholto`; `sholto-setup install --yes --no-run` | v1.1.0 overlaid in place; user file kept; old scripts removed; tools step re-run; `.version` = v1.1.0; no stage folder left | `· downloading v1.1.0`, tools step, `✓ done`. `NEW-IN-1.1.txt` present, `my-notes.txt` kept, both old scripts gone, no `app-new-*` left, `.version` = `v1.1.0`, exit 0 | PASS |
| 4 | Sholto started from `~/sholto` under Xvfb (`/proc/<pid>/exe` = `~/sholto/Sholto`), then `sholto-setup install --yes --no-run`, and `bash get-sholto.sh --no-run` | Refuses, changes nothing, exit 1 | `✗ Sholto is running from ~/sholto - close Sholto and run this again.` both ways, exit 1, `.version` still `v1.1.0`, no stage folder | PASS |
| 5 | Sholto closed; `latest` → v1.0.0; `cd ~/sholto && DISPLAY=:99 ./sholto-setup install --yes` (from inside the folder it overlays, with launch) | Overlays its own executable safely (rename, no relaunch needed on Linux), writes `.version`, starts Sholto | `· downloading v1.0.0`, `✓ done`, `.version` = `v1.0.0`, a new Sholto process from `~/sholto/Sholto` running; exit 0. Note: the launched Sholto inherits stdout, so `sholto-setup … \| tee` waits until Sholto exits, as the old `exec ./Sholto` did | PASS |
| 6 | `cd ~/sholto && ./sholto-setup --yes` (no verb: Sholto is beside it) | Runs `deps`: apt, ffmpeg found, GPU pack skipped, exit 0 | `Sholto — runtime dependencies`, `✓ ffmpeg + runtime libraries`, `✓ ffmpeg (/usr/bin/ffmpeg)`, `· No NVIDIA GPU driver found …`, `✓ Done.`, exit 0 | PASS |
| 7 | `./sholto-setup deps --no-gpu --yes` | GPU step skipped by flag | `· GPU pack skipped (--no-gpu)` | PASS |
| 8 | `deps --yes` with a fake `nvidia-smi` printing `550.54.14` | Driver too old: CPU, not fatal | `· NVIDIA driver 550 is older than 580 (CUDA 13) — stems will be separated on the CPU.`, exit 0 | PASS |
| 9 | `./sholto-setup verify` | Self-test runs for real; with the weights host blocked it must fail with the reason; real-time and GPU lines; exit 1 | `✗ stems NOT working (… self-test failed: Stem separation needs Meta's htdemucs weights, and they could not be downloaded from https://dl.fbaipublicfiles.com/… (… 403 …). Connect to the internet and try again.)`, `· Real-time audio: no PipeWire real-time group on this system (rtkit is used)`, `· no NVIDIA GPU driver`, exit 1 | PASS (correct failure; a passing self-test could not be run here, see Not proven) |
| 10 | `./sholto-setup verify --no-stems` | Same lines, stems a note, exit 0 | `· stems not working (…) — fine with --no-stems, stems are off`, exit 0 | PASS |
| 11 | `./sholto-setup bogus`; `./sholto-setup --help` | Usage error exit 2; help exit 0 | `sholto-setup: unknown command bogus` + usage, exit 2; help exit 0 | PASS |
| 12 | `cat get-sholto.sh \| SHOLTO_DIR="<scratch>/other dir" bash -s -- --no-run` | Installs into the folder with a space; `.desktop` Exec quoted | Installed there, exit 0; `Exec="<scratch>/other dir/Sholto"` | PASS |
| 13 | `sholto-setup verify --no-stems --dir "<scratch>/other dir"` | Verifies that folder's sholto-stems | Self-test ran `<scratch>/other dir/sholto-stems`, exit 0 | PASS |
| 14 | `install --tag v0.0.1` (no such release) | Clear message, exit 1 | `✗ no release v0.0.1 - see https://github.com/freedomfirst26/sholto/releases`, exit 1 | PASS |
| 15 | `install` with the API unreachable | Clear message, exit 1, nothing changed | `✗ could not reach GitHub to find the latest release: Connection refused (127.0.0.1:1)`, exit 1 | PASS |
| 16 | `install --tag v1.1.0` | Installs that tag | `· finding release v1.1.0...`, `/releases/tags/v1.1.0` requested, `.version` = `v1.1.0` | PASS |
| 17 | `./sholto-setup check-pins` and `check-pins --os windows` (real NuGet and PyPI downloads) | Every pinned file downloads, hash matches, each yields its libraries; installs nothing; exit 0 | Linux: 7/7 ok (onnxruntime-gpu 3 libraries, cuda-runtime 1, nvjitlink 1, cublas 3, cufft 2, curand 1, cudnn-cu13 10) in 21 s. Windows: 7/7 ok, same counts. Exit 0 both | PASS |
| 18 | `deps --yes` with a fake `nvidia-smi` printing `580.65.06` (real downloads, no GPU) | Pack downloaded, checked, staged and swapped into `~/.local/share/sholto/gpu` with `PACK-ID` | `✓ GPU pack installed at ~/.local/share/sholto/gpu` in 28 s: 21 files, 2.1 GB, `PACK-ID` = `ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40`, no `gpu-download-*`/`gpu-stage-*` left | PASS |
| 19 | `deps --yes` again (fake 580) | "already installed", no download | `✓ GPU pack already installed (~/.local/share/sholto/gpu)`, exit 0 | PASS |
| 20 | `verify --no-stems` (fake 580) / (no driver) | GPU status line | `· GPU pack installed (ort-1.32.0+…)` / `· no NVIDIA GPU driver` | PASS |
| 21 | `PACK-ID` removed, fake 580, network cut (`HTTPS_PROXY=http://127.0.0.1:1`), `deps --yes` | GPU failure is not fatal: retried 3 times, old files untouched, no marker written, no staging left, exit 0 | `… trying again (2/3)`, `(3/3)`, `✗ could not download microsoft.ml.onnxruntime.gpu.linux.1.32.0.nupkg`, `✗ GPU pack: onnxruntime-gpu failed — stems stay on the CPU`, `✓ Done.`, exit 0; 21 files before and after, no `PACK-ID`, no `gpu-*` folders | PASS |
| 22 | `~/sholto` a symlink to `<scratch>/other dir`; Sholto started through it (`/proc/<pid>/exe` = the link's target); `install --yes --no-run` | Refuses | **Before the fix: not refused** — it downloaded and overlaid the running app. After the fix: `✗ Sholto is running from <home2>/sholto - close Sholto and run this again.`, exit 1, `.version` unchanged; step 4 still refuses | FAIL → fixed, PASS |
| 23 | `script -qec "… bash get-sholto.sh --no-run"` (a pseudo-terminal: the `/dev/tty` branch, no `--yes`) into an empty home | Same install as step 1, through the terminal branch | Same lines as step 1, exit 0, `.version` = `v1.0.0`, `sholto.desktop` written | PASS |

## Bugs found and fixed

- **Running-app guard missed a linked install folder** (step 22). `RunningAppGuard` compared the process's executable
  path, which Linux reports with links resolved (`/proc/<pid>/exe`), against `~/sholto` as written. With `~/sholto` a
  symbolic link (a common way to keep a big app folder on another drive) a running Sholto was never seen and the
  update went ahead. Fix: `src/Sholto.App.Setup/Releases/RunningAppGuard.cs` also compares against the folder with every
  link resolved. Test: `RunningAppGuardTests.A_sholto_running_through_a_linked_install_folder_is_running`.
- **No way to test the install flow without publishing a release.** Added `SHOLTO_SETUP_URL` (get-sholto.sh) and
  `SHOLTO_RELEASES_API` (sholto-setup, `SetupOptionsFactory`, tested by `SetupOptionsFactoryTests`); documented in
  docs/developers.md › Testing the installer. They also let an RC be installed through get-sholto.sh.

## Docs checked against what sholto-setup does

- docs/install.md › Option 3: `git clone …/sholto.git` makes `sholto`, but the next line said `cd Sholto` (fails on
  Linux). Fixed.
- docs/install.md › Option 1: "Set `SHOLTO_DIR=/somewhere`" with a `curl | bash` line invites
  `SHOLTO_DIR=… curl … | bash`, which sets it for curl only. Now shows `curl … | SHOLTO_DIR=~/Music/sholto bash`
  (checked in step 12), and says an update keeps your own files in the folder and refuses while Sholto is open (steps 3, 4).
- docs/install.md options table: `--no-stems` was missing. Added.
- Checked and correct: the archive contents list; "asks for your password once"; "run the same command again to
  update" (steps 2, 3); `./sholto-setup` = runtime tools + GPU pack offer (step 6); `./sholto-setup install` adds the
  menu entry, a by-hand unpack + `./sholto-setup` does not (README's note); `--tag`, `--no-gpu`, `--yes`, `--no-run`,
  `--dir`/`SHOLTO_DIR`; verify's three lines; `install.sh --verify` hands over to `sholto-setup verify`;
  get-sholto.sh's comments. README's Linux install section needed no change.

## Not proven here (needs the maintainer's desktop, Task 13)

- A passing stem self-test: `dl.fbaipublicfiles.com` (Meta's weights) is not on this box's network allowlist, so
  `verify` could only show the failure path (step 9). See BLOCKED.md.
- CUDA actually used: no GPU here; the pack was installed with a faked driver version (step 18) but never loaded.
- The real-time group prompt and its sudo password from the terminal: this box has no PipeWire limits file, so there
  was no group to offer.
- Sound, the DDJ-FLX4 and a real desktop's app menu (the `.desktop` file was checked by content only;
  `update-desktop-database` is not installed here, which the installer skips silently).

## Notes (not bugs)

- Linux overlays the release onto `~/sholto`, so a file dropped from a newer release stays behind (step 5: going back
  to v1.0.0 kept `NEW-IN-1.1.txt`). By design: the folder may hold the user's own files.
- `sholto-stems` is 384 MB of the 412 MB archive.
- check-pins prints "1 libraries".

## Artifacts

Scratch only (not kept): the published layout, the two archives and the fake GitHub tree under the session scratchpad;
the logs quoted above are copied from the terminal.
