# Feature map

Everything Sholto does and does not do, on one page. Read it before you plan a feature or say something is missing;
the detail is in [features.md](features.md). It describes the code on this branch, so a line can be newer than the last release.

**Yes** = works. **Partly** = the note says what is missing. **Off** = built, switched off by default. **No** = not in Sholto.

## Decks

| Feature | Status | Note |
|---|---|---|
| Two decks | Yes | |
| Play, pause, brake | Yes | Controller, or **P** / **Shift + P**. No button on screen |
| CUE button | Yes | Controller only |
| Beat sync | Yes | Controller or AI assistant. No button on screen, no key |
| Magnalock (beats snap together) | Yes | Can be turned off |
| Tempo fader | Yes | ±6 %, ±10 %, ±16 %, WIDE. Controller only |
| Key lock | Yes | On from the start |
| Scratch, backspin, nudge | Yes | Jog wheel |
| Hot cues | Yes | 8 per track: colours, names, Hold mode |
| Memory cues | Yes | No limit: colours, names |
| Loops | Yes | Beat loops, manual loops, halve, double, reloop, saved loops, active loop |
| Beat jump | Yes | 4 to 32 bars, can be halved or doubled. Controller only |
| Phrase-queued start | Yes | IN and OUT markers; the DJ does the mix |
| Beatgrid and BPM editing | Yes | Nudge, BPM ±0.1, halve, double |
| Phase meter | Yes | |
| Tap tempo | No | |
| Slip mode | No | |
| Reverse, censor | No | Only by turning the platter backwards |
| Instant doubles | No | The same track can be loaded on both decks by hand |
| Key shift | No | The KEY SHIFT pad page only switches Key lock |
| Quantize switch | No | Cues and loops always snap to the beat |
| Four decks | No | |
| Timecode vinyl (DVS) | No | |

## Mixer and effects

| Feature | Status | Note |
|---|---|---|
| Volume, crossfader, trim, 3-band EQ, filter | Yes | Controller or AI assistant (no trim there). **No on-screen mixer** |
| Auto gain and limiter | Yes | |
| Headphone cue and mix | Yes | |
| Stems | Yes | Vocals, instrumental, drums: mute, solo, fade |
| Pad effects | Yes | 7, held on the pads: echo, crush, roll, trans, reverb, flanger, filter |
| Effects rack (several at once, wet/dry) | No | |
| One-shot sampler | No | The SAMPLER pads control stems |
| Slicer | No | |
| Microphone input | No | |
| Rust sound engine | Off | Experimental second engine, chosen in Settings, from the next start |

## Library

| Feature | Status | Note |
|---|---|---|
| mp3, FLAC, WAV, AIFF, M4A/AAC | Yes | M4A/AAC needs ffmpeg |
| BPM, beatgrid, key, song sections | Yes | Worked out on the computer |
| Search ranked by fit with the other deck | Yes | Initials, `bpm:`, `key:`, tags |
| Crates, tags, star ratings, genres | Yes | |
| Set lists with planned joins | Yes | Built through an AI assistant; edited on screen |
| Rekordbox library import | Off | `Features.RekordboxImport`; not yet tried on a real library |
| Smart crates (fill themselves by rule) | No | |
| Play history | No | |
| Serato, Traktor or M3U import | No | |
| USB export for club players | No | |
| Streaming services | No | |

## Seeing the music

| Feature | Status | Note |
|---|---|---|
| Frequency-coloured waveforms | Partly | 3-BAND only; RGB is greyed out |
| Section map and section colours | Yes | |
| Vocal bars and vocal clash warning | Yes | Needs stems |
| Themes | Yes | 11, plus your own |
| Waveform zoom | No | |
| Video | No | |

## Recording, help and hardware

| Feature | Status | Note |
|---|---|---|
| Record the mix | Yes | WAV |
| Live broadcast | No | |
| AI assistant (MCP) | Yes | Can be turned off in Settings |
| Guided tour at first start | Yes | |
| Controller guide on screen | Yes | DDJ-FLX4 only |
| Problem report, system report | Yes | |
| DDJ-FLX4 | Yes | |
| 17 more controllers | Partly | Experimental: [devices.md](devices.md) |
| MIDI learn (map your own controller) | No | |
| Mixing with no controller | No | Needs an on-screen mixer and deck buttons |
| Windows, macOS | No | Linux only |

## Keeping this page true

A change that adds, removes or switches a feature updates its row here in the same change.
