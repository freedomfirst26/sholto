# Promo video screen captures

Captured by `tools/Sholto.Interface.MainUI.Harness/PromoCaptures/capture.sh` (the real MainWindow, rendered headless
over the made-up demo library: no real artist names, no real files). One session look throughout: 1920x1080 window,
theme The Birthday Massacre, deck 1 = Aurelia Vance - Midnight Circuit (Extended Mix), deck 2 = Lumen Society -
Signal Fire, both at 175 BPM. 30 fps, deck time stepped exactly 1/30 s per frame; one bar (1.371 s) of handle at each end.

- `preview/` — 1920x1080 H.264 (CRF 26) previews of every clip, small enough for git (about 15 MB together).
- `sheets/` — a 12-frame contact sheet per clip.
- `masters.tsv` — what the masters were: 3840x2160 (C10 1920x1080) H.264 CRF 14, yuv420p, +faststart, about 180 MB
  together. They are not in git (over the 20 MB limit) and could not be published as a release asset from the
  cloud session (see BLOCKED.md). Regenerate them with:

```bash
bash tools/Sholto.Interface.MainUI.Harness/PromoCaptures/capture.sh /tmp/promo   # writes /tmp/promo/out, ~2 h on 4 cores
```

| Clip | Shot | Shows | Length |
|---|---|---|---|
| c01-hook | 1 hook | both decks playing, phase locked | 6 bars, 8.23 s |
| c02-stems | 2 stems | Shift + HI turned down over beats 1-4 of bar 2; the VOX chip fades | 6 bars, 8.23 s |
| c03-magnalock | 3 Magnalock | deck 2 200 ms off; jog nudges shrink the arrow to -64 ms, then Magnalock snaps it to +0 ms and the link turns green | 6 bars, 8.23 s |
| c04-search | 4 search | search open; m, c, e, m typed one per beat | 5 bars, 6.87 s |
| c05-faceplate | 6 faceplate | on-screen controller guide; platter touch, EQ LOW, crossfader, PLAY | 5 bars, 6.87 s |
| c06-sections | 7 section map | both decks playing, for a pan across the overview strip | 5 bars, 6.87 s |
| c07-vocal-clash | 8 vocal clash | badge counts "Vocal clash in 5 bars" down to beats, then "Vocals clashing", hatched spans | 6 bars, 8.23 s |
| c08-pad-fx | 9 pad FX | Roll, Echo, Crush, Trans held one beat each; FX chip on deck 1 | 5 bars, 6.87 s |
| c09-backspin | 10 backspin | platter whipped back, released, spins down | 5 bars, 6.87 s |
| c10-themes | 11 themes | a theme per bar: Birthday Massacre, Prodigy, Aphex Twin, Type O Negative, Dimmu Borgir, Serato (1x) | 7 bars, 9.60 s |
| c11-track-list | 12 Track List | search open; Track List key clicked on two rows, the count goes 0 -> 2 | 5 bars, 6.87 s |
| c12-cues-record | 13 cues/record | the mix recording starts (record dot, 1:02:03). The hot cues and loop do **not** show (harness gap) | 5 bars, 6.87 s |
