#!/usr/bin/env bash
# Re-takes the README/docs screenshots with the real app renderer (MainUI harness, headless).
#   bash tools/Sholto.Interface.MainUI.Harness/DocScreenshots/capture.sh [WORKDIR] [HERO_THEME]
# Needs ffmpeg (makes a silent, tagged demo library from tracks.tsv and set-tracks.tsv) and python3 with Pillow.
# Writes pictures/*.webp; look at every image before committing it.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../../.." && pwd)"
WORK="${1:-$(mktemp -d)}"
HERO="${2:-The Birthday Massacre}"
. "$HERE/harness-runs.sh"
make_library "$WORK/library"
make_library "$WORK/set-library" "$HERE/set-tracks.tsv"
python3 "$HERE/scenarios.py" "$WORK" "$HERO"
build_harness
run_scenarios "$WORK"/sc/*.json
python3 "$HERE/compose.py" "$WORK" "$ROOT/pictures"
echo "raw captures in $WORK/raw"
