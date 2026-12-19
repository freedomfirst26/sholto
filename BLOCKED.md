# BLOCKED

## 4K master clips not published
The twelve promo masters (3840x2160, H.264 CRF 14, about 180 MB together; list in `assets/capture/masters.tsv`) are
over the ~20 MB git limit, and creating a GitHub release to hold them as assets is refused for this session type
(`POST repos/freedomfirst26/sholto/releases` -> HTTP 403 "Creating, editing, or deleting releases is not permitted for
this session type"). Pushing to the sholto-promo repo is outside this session's GitHub scope.
What is in git instead: 1080p previews and contact sheets in `assets/capture/` (17 MB).
To get the masters: run `bash tools/Sholto.Interface.MainUI.Harness/PromoCaptures/capture.sh /tmp/promo` on any machine
with the .NET 10 SDK, ffmpeg, python3-pil and fonts-noto-core (about 2 hours on 4 cores; no GPU or X server needed),
then upload `/tmp/promo/out/*.mp4` to sholto-promo `assets/capture/`.

## C12: hot cues and the loop do not show in the harness
The HOT CUE pad presses (midi ch 8 notes 0-3) and BeatLoopToggle reach the App as HotCuePad / BeatLoopToggle, but no
cue marker or loop appears, also with the demo database attached first (and the hot cue store attached as
AppLifecycle does; tried and reverted). C12 shows only the mix recording starting. Fallback for the edit: use
C12 for the record dot and time, and leave the cue/loop claim out of shot 13 or show it on the faceplate (C5).
