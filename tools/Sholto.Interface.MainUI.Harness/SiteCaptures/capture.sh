#!/usr/bin/env bash
# Regenerates the site's animations and stills, and the README pictures made from the same shots, with the real app
# renderer (MainUI harness, headless). Every song is made up (DocScreenshots/tracks.tsv) and the videos are silent.
#   bash tools/Sholto.Interface.MainUI.Harness/SiteCaptures/capture.sh [WORKDIR] [SCENARIO...]
# Run DocScreenshots/capture.sh first: vocal-clash and record-mix are copies of its pictures.
# Needs ffmpeg and python3 with Pillow. Writes site/assets/* and four files in pictures/. Look at every output before
# committing it, then run node tools/site-card/render.js (link-preview card) and node "$HERE/assistant-picture.js" (pictures/own-ai.webp)
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../../.." && pwd)"
WORK="${1:-$(mktemp -d)}"; shift || true
. "$HERE/../DocScreenshots/harness-runs.sh"
make_library "$WORK/library"
python3 "$HERE/scenarios.py" "$WORK"
build_harness
if [ $# -gt 0 ]; then run=(); for n in "$@"; do run+=("$WORK/sc/$n.json"); done; else run=("$WORK"/sc/*.json); fi
run_scenarios "${run[@]}"
python3 "$HERE/encode.py" "$WORK" "$ROOT/site/assets" "$ROOT/pictures"
echo "raw captures in $WORK/raw"
