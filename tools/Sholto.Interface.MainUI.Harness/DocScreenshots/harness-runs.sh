# Shared by DocScreenshots/capture.sh and SiteCaptures/capture.sh; source it, with ROOT set to the repo root.

# make_library DIR [TRACKS_TSV]: a silent, tagged MP3 per line of the list (tracks.tsv). The songs and artists are made up.
make_library() {
  mkdir -p "$1"
  while IFS=$'\t' read -r artist title seconds _bpm _key; do
    local f="$1/$artist - $title.mp3"
    [ -f "$f" ] || ffmpeg -nostdin -loglevel error -f lavfi -i anullsrc=r=22050:cl=mono -t "$seconds" \
      -c:a libmp3lame -b:a 8k -metadata artist="$artist" -metadata title="$title" "$f"
  done < "${2:-$ROOT/tools/Sholto.Interface.MainUI.Harness/DocScreenshots/tracks.tsv}"
}

# Release: the deck's key finder reads every loaded track, and takes about a minute each in Debug.
build_harness() {
  dotnet build "$ROOT/tools/Sholto.Interface.MainUI.Harness" -c Release -nologo -v q -m:2 -nodeReuse:false -p:UseSharedCompilation=false
}

run_one() {
  # Set lists are behind an off-by-default flag; their pictures are taken with it on, in the size they were designed at.
  local extra=()
  case "$(basename "$1")" in set-*) extra=(SHOLTO_HARNESS_SETLISTS=1 SHOLTO_HARNESS_WINDOW=1440x1038);; esac
  env "${extra[@]}" dotnet run -c Release --no-build --project "$ROOT/tools/Sholto.Interface.MainUI.Harness" -- ui --scenario "$1" > "${1%.json}.out" 2>&1 || true
  # A scenario that breaks off half-way still exits 0, leaving its last screenshots untaken.
  if grep "^error:" "${1%.json}.out"; then echo "scenario failed: $1" >&2; return 1; fi
}

# run_scenarios FILE...: a scenario mostly waits in real time, so JOBS of them run at once (JOBS=1: one by one).
run_scenarios() {
  export -f run_one; export ROOT
  printf '%s\0' "$@" | xargs -0 -n 1 -P "${JOBS:-4}" bash -c 'run_one "$1"' _
}
