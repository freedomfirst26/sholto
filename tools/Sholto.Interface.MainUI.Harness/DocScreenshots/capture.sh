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
# make_library TRACKS_TSV FOLDER: one silent, tagged mp3 per line.
make_library() {
  mkdir -p "$2"
  while IFS=$'\t' read -r artist title seconds _bpm _key; do
    f="$2/$artist - $title.mp3"
    [ -f "$f" ] || ffmpeg -nostdin -loglevel error -f lavfi -i anullsrc=r=22050:cl=mono -t "$seconds" \
      -c:a libmp3lame -b:a 8k -metadata artist="$artist" -metadata title="$title" "$f"
  done < "$1"
}
make_library "$HERE/tracks.tsv" "$WORK/library"
make_library "$HERE/set-tracks.tsv" "$WORK/set-library"
python3 "$HERE/scenarios.py" "$WORK" "$HERO"
dotnet build "$ROOT/tools/Sholto.Interface.MainUI.Harness" -nologo -v q -m:2 -nodeReuse:false -p:UseSharedCompilation=false
for s in "$WORK"/sc/*.json; do
  # Set lists are behind an off-by-default flag; their pictures are taken with it on, in the size they were designed at.
  extra=()
  case "$(basename "$s")" in set-*) extra=(SHOLTO_HARNESS_SETLISTS=1 SHOLTO_HARNESS_WINDOW=1440x1038);; esac
  env "${extra[@]}" dotnet run --no-build --project "$ROOT/tools/Sholto.Interface.MainUI.Harness" -- ui --scenario "$s" > "${s%.json}.out" 2>&1
  # A scenario that breaks off half-way still exits 0, leaving its last screenshots untaken.
  if grep "^error:" "${s%.json}.out"; then echo "scenario failed: $s" >&2; exit 1; fi
done
python3 "$HERE/compose.py" "$WORK" "$ROOT/pictures"
echo "raw captures in $WORK/raw"
