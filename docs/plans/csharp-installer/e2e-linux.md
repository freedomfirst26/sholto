# sholto-setup end to end on Linux (cloud box, 2026-12-19)

The Linux half of [Task 13](plan.md#task-13-prove-it-on-hardware-v-after-an-rc-tag-carrying-tasks-1-12), run the
way a user runs it, in a cloud container instead of the maintainer's desktop. What only the desktop can prove (a real
NVIDIA card, the sudo password prompt on a terminal, an install made by the old scripts, PipeWire) is listed at the
end and still waits for the RC.

## Set-up

- **Box:** Ubuntu 24.04 (noble) container, x86-64, running as root (so `sudo` asks no password), no `/dev/tty`,
  no NVIDIA driver, no `update-desktop-database`, no PipeWire limits file. Network through an allowlist proxy.
- **Code:** `origin/develop` at f0d48a7, plus this branch's changes (the switches and fixes below).
- **Release layout:** built exactly as `.github/workflows/release.yml` does for `linux-x64`: the three `dotnet publish`
  commands with the same flags into `dist/`, the beat model fetched from the `models-v1` release and checked against
  its SHA-256, `README.md LICENSE NOTICE TRADEMARKS.md THIRD-PARTY-NOTICES.md docs/license.md sholto.png` copied,
  `*.pdb` removed, `tar -C dist -czf`. Result: `sholto-linux-x64.tar.gz` 411.8 MB (`Sholto` 110 MB, `sholto-stems`
  403 MB, `sholto-setup` 39.7 MB before compression), and `sholto-setup-linux-x64` copied out as the standalone asset.
  Tags used: `v9.9.0-rc.1`, then `v9.9.1` (same files plus `NEW-IN-v9.9.1.txt`), `v9.9.2`, `v9.9.3`.
- **Stand-in for GitHub:** a static folder served by `python3 -m http.server 8765 --bind 127.0.0.1`, holding
  `releases/latest` and `releases/tags/<tag>` (GitHub's JSON: `tag_name` and the assets' `browser_download_url`)
  and `download/<tag>/sholto-linux-x64.tar.gz`. There was no way to point the installer at it, so this branch adds
  one switch to each program (finding 5): `SHOLTO_SETUP_URL` for get-sholto.sh and `SHOLTO_RELEASES_API` for
  sholto-setup. Documented in `docs/developers.md` › Testing the installer.
- **Clean HOME:** each scenario ran with `HOME` set to a new empty folder (`home1`, `home2`, `home3`), so `~/sholto`,
  `~/.cache/sholto`, `~/.local/share/applications` and `~/.local/share/sholto/gpu` all start absent.

Below, `ONE-LINER` stands for

```bash
cat get-sholto.sh | SHOLTO_SETUP_URL=file://$S/www/download/v9.9.0-rc.1/sholto-setup-linux-x64 \
  SHOLTO_RELEASES_API=http://127.0.0.1:8765/releases bash -s -- <options>
```

which is the documented `curl -fsSL …/get-sholto.sh | bash -s -- <options>` with the script read from the checkout.

## Results

| # | Step | Command | Expected | Actual | Result |
|---|---|---|---|---|---|
| 1 | Fresh install, no terminal | `HOME=home1 ONE-LINER --no-run` | sholto-setup lands in `~/.cache/sholto`, runs `install --yes` (no `/dev/tty`); release unpacked into `~/sholto`; apt run; ffmpeg found; no GPU; `.version` written; exit 0 | `~/.cache/sholto/sholto-setup` (755). "finding the latest release… downloading v9.9.0-rc.1 into ~/sholto… downloading sholto-linux-x64.tar.gz (411.8 MB)", apt "ffmpeg is already the newest version", `✓ ffmpeg + runtime libraries`, `✓ libpulse.so` (link created), `✓ ffmpeg (/usr/bin/ffmpeg)`, "No NVIDIA GPU driver found — stems will be separated on the CPU", `✓ done`. Exit 0, 6.4 s | PASS |
| 2 | Files land in `~/sholto` | `ls -a ~/sholto` | every archive file, executables 755, no `app-new-*` stage or download left | `.version LICENSE NOTICE README.md Sholto THIRD-PARTY-NOTICES.md TRADEMARKS.md docs/ models/ sholto-setup sholto-stems sholto.png`; `Sholto`, `sholto-setup`, `sholto-stems` are `-rwxr-xr-x`; no stage; `.version` = `v9.9.0-rc.1` | PASS |
| 3 | App-menu entry | `cat ~/.local/share/applications/sholto.desktop` | `Exec`, `Path`, `Icon` point into `~/sholto` | `Type=Application`, `Name=Sholto`, `Exec=…/home1/sholto/Sholto`, `Path=…/home1/sholto`, `Icon=…/home1/sholto/sholto.png`, `Terminal=false`, `Categories=AudioVideo;Audio;Music;` (no `update-desktop-database` on the box, so none was run, as designed) | PASS |
| 4 | Verify | `~/sholto/sholto-setup verify` | stems self-test ok, real-time line, GPU line, exit 0 | Self-test could not fetch Meta's weights: `dl.fbaipublicfiles.com` is refused by this box's network allowlist (HTTP 403 from the proxy). It said so clearly ("stems NOT working … could not be downloaded from https://dl.fbaipublicfiles.com/… Connect to the internet and try again"), then "Real-time audio: no PipeWire real-time group on this system (rtkit is used)", "no NVIDIA GPU driver"; exit 1 | BLOCKED (network; see "Not proven here" below) |
| 4b | Verify without stems | `~/sholto/sholto-setup verify --no-stems` | the stem failure becomes a note; exit 0 | "stems not working (…) — fine with --no-stems, stems are off", same two lines; exit 0 | PASS |
| 5 | Help and usage errors | `sholto-setup --help`; `sholto-setup bogus` | usage, exit 0; reason + usage, exit 2 | as expected (0 and 2) | PASS |
| 6 | Re-run, same release | `HOME=home1 ONE-LINER --no-run` | "already installed", no download, exit 0 | "v9.9.0-rc.1 is already installed in ~/sholto", menu entry rewritten, no download, no apt; exit 0 | PASS |
| 7 | Update to a new release | put `install-deps.sh`, `sholto-deps.sh`, `get-sholto.sh` (old scripts) and `my-notes.txt` in `~/sholto`; `latest` → v9.9.1; `ONE-LINER --no-run` | new release unpacked over, user file kept, the three retired scripts removed, tools re-checked, `.version` = v9.9.1 | downloaded, apt, ffmpeg ok; `NEW-IN-v9.9.1.txt` present, `my-notes.txt` kept, the three scripts gone, no stage left, `.version` = `v9.9.1`; exit 0 | PASS |
| 8 | Install and launch | Xvfb on `:99`; `latest` → v9.9.2; `DISPLAY=:99 ONE-LINER` (no `--no-run`) | updates, then starts Sholto from `~/sholto` | updated to v9.9.2 and started `~/sholto/Sholto` (pid 2217); a screen grab of `:99` shows the first-run "Where are your music and analysis folders?" dialog | PASS |
| 9 | Refuse while Sholto runs | with pid 2217 running, `latest` → v9.9.3; `ONE-LINER --no-run`; also `~/sholto/sholto-setup install --no-run` | refuses before downloading, nothing changed, exit 1 | both: "✗ Sholto is running from ~/sholto - close Sholto and run this again."; exit 1; `.version` still `v9.9.2` | PASS |
| 10 | Update after closing it | `kill 2217`; `ONE-LINER --no-run` | updates to v9.9.3 | downloaded, tools ok, `.version` = `v9.9.3`; exit 0 | PASS |
| 11 | `deps` by default beside Sholto | `cd ~/sholto && ./sholto-setup` | no verb beside Sholto means `deps` | "Sholto — runtime dependencies", ffmpeg ok, no GPU, `✓ Done.`; exit 0 | PASS |
| 12 | ffmpeg missing, apt fails | `apt-get remove ffmpeg`; fresh `HOME=home2`; a fake `sudo` that exits 1 first on `PATH`; `ONE-LINER --no-run` | install fails with exit 1, menu entry written, **no** `.version` (so the next run retries), tells the user what to do | "apt-get update failed…", "apt-get install failed: install ffmpeg, libpulse0, libfontconfig1 and libglib2.0-0 by hand", "ffmpeg not found: Sholto cannot read M4A/AAC files without it", "Sholto is installed, but its tools are not ready (see above). Fix the problem, then run: …/sholto-setup deps"; exit 1; no `.version`; `sholto.desktop` written. **But** the tools step also printed `✓ Done.` between the failure and the warning (finding 1, fixed) | PASS after fix |
| 13 | ffmpeg missing, apt works | same `HOME=home2`, real `sudo`; `ONE-LINER --no-run` | archive downloaded again (no `.version`), apt installs ffmpeg, `.version` written | apt "Setting up ffmpeg (7:6.1.1-3ubuntu5)", `✓ ffmpeg (/usr/bin/ffmpeg)`, `.version` = `v9.9.3`; exit 0 | PASS |
| 14 | Same with the fixed binary | rebuilt sholto-setup; remove ffmpeg; `PATH=fake-sudo ./sholto-setup deps --no-gpu`, then `./sholto-setup deps --no-gpu` | failure ends on the warning, no `Done.`; exit 1; then ffmpeg installed; exit 0 | "✗ Sholto's runtime tools are not ready (see above). Fix the problem, then run this again."; exit 1; then apt installed ffmpeg, `✓ Done.`; exit 0 | PASS |
| 15 | GPU: no driver | any run above | skipped, not an error | "No NVIDIA GPU driver found — stems will be separated on the CPU (the GPU pack is optional)."; exit 0 | PASS |
| 16 | GPU: old driver | fake `nvidia-smi` printing `575.10.02` on `PATH`; `./sholto-setup deps` | skipped with the reason | "NVIDIA driver 575 is older than 580 (CUDA 13) — stems will be separated on the CPU."; exit 0 | PASS |
| 17 | GPU: `--no-gpu` | fake driver 590; `./sholto-setup deps --no-gpu` | skipped | "GPU pack skipped (--no-gpu)"; exit 0 | PASS |
| 18 | GPU: network down | fake driver 590; `HTTPS_PROXY=http://127.0.0.1:9 ./sholto-setup deps` | 3 tries, then fails gracefully, no pack, nothing left over, exit 0 | "…nupkg: Connection refused (127.0.0.1:9), trying again (2/3)", "(3/3)", "could not download …", "GPU pack: onnxruntime-gpu failed — stems stay on the CPU"; exit 0; `~/.local/share/sholto/` empty | PASS |
| 19 | GPU: install (no card, fake driver 590) | `./sholto-setup deps` | 7 files downloaded and checked, pack swapped in with `PACK-ID` | nupkg + 6 wheels (1.37 GB) in 24 s; `~/.local/share/sholto/gpu` holds `libonnxruntime*.so` (3), `libcudart`, `libnvJitLink`, `libcublas`/`Lt`, `libnvblas`, `libcufft`/`w`, `libcurand`, 10 `libcudnn*`, and `PACK-ID` = `ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40` | PASS |
| 20 | GPU: re-run | `./sholto-setup deps`; `./sholto-setup verify --no-stems` | "already installed", no download; verify reports it | "✓ GPU pack already installed (…/gpu)"; verify: "GPU pack installed (ort-1.32.0+cuda-13.5.76+cudnn-9.29.0.40)" | PASS |
| 21 | check-pins, Linux | `./sholto-setup check-pins` | 7 files, each hash ok, nothing installed, exit 0 | 7 ✓ lines (onnxruntime-gpu 3 libraries, cuda-runtime 1, nvjitlink 1, cublas 3, cufft 2, curand 1, cudnn 10); 21 s; exit 0. Said "1 libraries" (finding 2, fixed) | PASS |
| 22 | check-pins, Windows | `./sholto-setup check-pins --os windows` | the 7 Windows files check out | 7 ✓ lines; 28 s; exit 0 | PASS |
| 23 | Real-time group, no person | a PipeWire limits file (`@pipewire - rtprio 95`) and a `pipewire` group the user is not in; `./sholto-setup deps --no-gpu` without a terminal, and under `script` (a pty) with `--yes` | explains, prints the command, never runs sudo | both: "Music can drop out … unless you are in the 'pipewire' group…", "Not changing groups automatically. To fix it, run: sudo usermod -aG pipewire $USER"; verify: "✗ Real-time audio: you are not in the 'pipewire' group … fix: sudo usermod -aG pipewire $USER, then log out and back in" | PASS |
| 24 | `SHOLTO_DIR` with a space | fresh `HOME=home3`; `SHOLTO_DIR="$HOME/My Apps/dj" ONE-LINER --no-run --no-gpu` | installs there; `.desktop` quotes the path | installed into `~/My Apps/dj`; `Exec="…/home3/My Apps/dj/Sholto"`, `Path=…/My Apps/dj`; nothing in `~/sholto` | PASS |

## Findings

1. **Fixed: a failed tools step still printed `✓ Done.`** `SetupFlow.ToolsAsync` (src/Sholto.App.Setup/Flow/SetupFlow.cs)
   printed `Done.` whatever the runtime tools returned, so step 12 read "ffmpeg not found … ✓ Done. ✗ Sholto is
   installed, but its tools are not ready". Now `Done.` prints only when the tools are ready, and `deps` ends a failure
   with "Sholto's runtime tools are not ready (see above). Fix the problem, then run this again." Test:
   `SetupFlowTests.Failed_tools_never_end_on_done`.
2. **Fixed: "ok, 1 libraries"** in `check-pins` (src/Sholto.App.Setup/Gpu/GpuPinChecker.cs). Test:
   `GpuPinCheckerTests.A_wheel_with_one_library_says_library`.
3. **Fixed (docs): `cd Sholto` after `git clone …/sholto.git`.** The clone folder is `sholto`; Linux paths are
   case-sensitive, so the documented build-from-source steps failed at `cd`. README.md, docs/install.md and
   site/index.html now say `cd sholto`.
4. **Fixed (docs): the GPU pack is not "offered".** README.md, docs/install.md and site/index.html said the
   installer "offers" the GPU pack; it asks nothing and downloads about 2 GB by itself when `nvidia-smi` reports
   driver 580 or newer (steps 15-19). They now say so, and where it goes (`~/.local/share/sholto/gpu`) and that
   `--no-gpu` skips it. docs/install.md also gained the missing `check-pins` and `--no-stems` rows, that a re-run with
   the current release only re-checks the menu entry (step 6), and that the installer will not replace a running
   Sholto (step 9).
5. **Added: a test switch.** Nothing let the installer run against a local release, and an RC could not be tried
   through `get-sholto.sh` at all (`releases/latest` skips prereleases). `get-sholto.sh` now reads
   `SHOLTO_SETUP_URL` (default unchanged) and sholto-setup reads `SHOLTO_RELEASES_API` through the new
   `SetupOptionsFactory` (default unchanged). Tests: `SetupOptionsFactoryTests`,
   `ReleaseScriptsTests.The_bootstrap_can_fetch_the_installer_from_elsewhere_for_a_test_or_an_RC`.

Seen, not changed:

- After a failed tools step the advice is "run …/sholto-setup deps". That fixes the tools, but `deps` never writes
  `.version`, so the next one-liner downloads the 412 MB archive again before it says "done" (step 13). Harmless, by
  design (a missing `.version` means "retry the whole install").
- Re-running with the current release skips the tools step entirely (step 6), so the one-liner does not re-check
  ffmpeg on a current install; `./sholto-setup` (deps) does. The docs now say this.
- On noble, `libglib2.0-0` resolves to `libglib2.0-0t64`; apt handles it (step 1).
- `release.yml` publishes `sholto-stems` with `IncludeNativeLibrariesForSelfExtract=true` (403 MB, no
  `libonnxruntime.so` beside it), while `install.sh` leaves that flag out and says "its ONNX Runtime library stays a
  separate file (the GPU pack can stand in for it)". Whether the release build's stem worker really loads the pack's
  `libonnxruntime.so` can only be shown on the desktop's NVIDIA card (`verify` ending `(cuda)`): worth watching in
  the RC check below.
- The release archive has `./`-prefixed entries; `TarFile.ExtractToDirectory` handles them (step 2).

## Not proven here (still for the RC on the maintainer's desktop)

- The stem self-test passing (step 4): `dl.fbaipublicfiles.com` is not reachable from this box (the proxy answers HTTP 403); `verify` said so clearly and exited 1, and `--no-stems` exited 0.
- The sudo password prompt reading from the terminal under `curl | bash` (this box has no `/dev/tty` and runs as root).
- The interactive real-time prompt (y/n) and `usermod` actually running.
- A real NVIDIA card: `verify` ending `self-test ok (cuda)` with the pack installed.
- An existing install made by the old scripts (pack with an LF `PACK-ID`, old `install-deps.sh` in `~/sholto`):
  steps 7 and 20 cover both with stand-ins.
- `update-desktop-database` (not installed here) and the menu entry opening Sholto from a real desktop.
