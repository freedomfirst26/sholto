<img src="pictures/sholto-icon.svg" width="120" align="right" alt="Sholto"/>

# Sholto

DJ software for mixing your own music — a free alternative to Rekordbox and Serato.

[![Download the latest release](https://img.shields.io/github/v/release/freedomfirst26/sholto?label=Download&style=for-the-badge)](https://github.com/freedomfirst26/sholto/releases/latest) [![Website](https://img.shields.io/badge/Website-freedomfirst26.github.io%2Fsholto-1f6feb?style=for-the-badge)](https://freedomfirst26.github.io/sholto/)

**▶ [See Sholto in action on its website](https://freedomfirst26.github.io/sholto/)**

[![Sholto in The Birthday Massacre theme — two real tracks loaded on two decks, with section maps, 3-BAND waveforms and spinning discs](pictures/sholto-hero.webp)](https://freedomfirst26.github.io/sholto/)

## Controllers

| Controller | Status |
|---|---|
| **Pioneer DDJ-FLX4** | <img src="pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> |
| **Pioneer** DDJ-400, 200, 800, 1000, 1000SRT, FLX6, FLX10, SB3, SR2, SX3 | <img src="pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> |
| **Hercules** Inpulse 200, 300, 500, Starlight | <img src="pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> |
| **Numark** Mixtrack Pro FX, Mixtrack Platinum FX, Party Mix | <img src="pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> |

Experimental means nobody has confirmed it on a real unit yet, and it needs a version newer than v1.5.1.
[What works on each, and how to test yours](docs/devices.md).

## Testers wanted

**Got a Pioneer DDJ-FLX4 and a Linux computer?** Install Sholto, mix two of your own songs, and
[tell us what worked and what got in the way](https://github.com/freedomfirst26/sholto/issues/new?template=tester.yml). Ten minutes is plenty, and "I got stuck installing it" is just as useful.

Have a different controller? Only the FLX4 is confirmed on a real unit; 17 others are in the download as experimental and need testers. [Tell us which one you have](https://github.com/freedomfirst26/sholto/issues/new?template=tester.yml) so we know what to test next.

## Features

| Feature | What it does |
|---|---|
| **Stems, built in** | Splits each track into vocals, instrumental and drums. Two ways to play them: press the SAMPLER pads to switch each stem on and off, or hold SHIFT and turn the EQ knobs to fade them. |
| **Bring your own AI** | Ask the AI assistant you already use for songs of yours that fit, a track on deck 2 in sync, or a hot cue on the drop, and it does it in the open app. You choose and you play. Nothing connects until you connect it, with one command; a switch in Settings turns it off. Made with MCP. [Connect yours](docs/bring-your-own-ai.md) Or pick your songs and tell it how the set should run: it lays out the order and plans the joins; you change what you like and play it. |
| **3-BAND waveform** | Bass blue, mids amber, highs white, so every kick and drop stands out. |
| **Section map** | The whole song as coloured blocks (intro, build, drop, breakdown) with phrase lines every 8, 16 and 32 bars; the same colours run along the top of the waveform. |
| **Beat, tempo and key** | Finds the BPM, downbeats and key (with Camelot code) of every track, on your own computer. |
| **Magnalock and BEAT SYNC** | Bring two tracks close and the beats snap together, or press BEAT SYNC to lock them. Key lock keeps each track in its key when the tempo moves. |
| **DDJ-FLX4, drawn on screen** | Plug in a Pioneer DDJ-FLX4 <img src="pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> and it works; the on-screen guide explains every control. Seventeen more from Pioneer, Hercules and Numark <img src="pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> may work in part, with no on-screen guide. [Supported devices](docs/devices.md) |
| **Search, crates and tags** | Find a track by name, initials, BPM, key, tag or crate; group tracks into crates and label them with tags. |
| **Hot cues and memory cues** | A tab on each deck's right edge shows which hot cues are set, in their colours, and slides out a list to set, name, recolour, jump to and delete them. Each cue's pad either plays on or plays only while held. A switch at the top shows the track's memory cues and saved loops. |
| **Mixing** | 3-band EQ, a filter knob and headphone cue on each deck. Seven pad effects (echo, crush, roll, trans, reverb, flanger, filter) on the FLX4's PAD FX1 page. Start the next track on the phrase, in time, with markers that count down your mix. |
| **Loops** | Beat loops you can halve and double, or set your own with LOOP IN and LOOP OUT and save them with the track. |
| **Vocal clash warning** | Marks in red where both decks' vocals will overlap and counts the bars down to it. |
| **Set lists** | A saved running order with every join planned: ask your AI assistant for one, adjust it on screen, then play it. You load, queue and mix each song; Sholto starts it on its planned bar. |
| **Record your mix** | One click records your mix to a WAV file, in your Music folder or a folder you choose. |
| **Auto gain** | Every track plays at the same loudness, loud masters and quiet ones alike, so you don't ride TRIM on each new track. |
| **Themes** | Eleven colour themes, tried on the whole app in the Layout Wizard before you keep one. |
| **Your files** | Plays mp3, FLAC, WAV, AIFF and M4A. |
| **Problem reports** | If something goes wrong, Settings ▸ Save a problem report… puts the logs in one zip for you to send. Nothing is sent by itself. |
| **Guided tour** | Shows you each part of the screen and lets you try the moves. Replay it any time with F1 or the "?" at the top right. |

**[Everything Sholto does →](docs/features.md)**

## Install

**You need:** 64-bit Linux (Ubuntu, Mint, Pop!_OS or Debian).
Mixing also needs a controller: the crossfader, channel faders, EQ, filter, stem levels and pad effects are not on the screen yet. Without one, the mouse and keyboard search, load, play, set cues and loop.

Made for the Pioneer DDJ-FLX4 <img src="pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported">. Seventeen more from Pioneer, Hercules and Numark <img src="pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> may work in part. Any other controller doesn't work. [Supported devices](docs/devices.md).

### Linux

#### Step 1: Install

**One command** — downloads the latest release into `~/sholto`, installs the tools it
needs (asks for your password once), adds Sholto to your app menu and starts it.
Run it again to update.

```bash
curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash
```

**Or by hand** — download `sholto-vX.Y.Z-linux-x64.tar.gz` from the
[latest release](https://github.com/freedomfirst26/sholto/releases/latest), then:

```bash
mkdir -p ~/sholto
tar -xzf ~/Downloads/sholto-*-linux-x64.tar.gz -C ~/sholto
cd ~/sholto
./sholto-setup
./Sholto
```

`./sholto-setup` installs the tools Sholto needs; run it again any time to re-check them.

#### Step 2: Run it

Open **Sholto** from your app menu, or run it in a terminal:

```bash
~/sholto/Sholto
```

(Installed by hand? The app-menu entry is only added by the one-command install.)

No .NET needed — the download is self-contained. If the music drops out when your
computer is busy, the installer will offer to add you to the PipeWire real-time group
(then log out and back in); see [docs/install.md](docs/install.md).

**GPU pack (optional, NVIDIA only):** on a PC with an NVIDIA card (driver 580 or newer) the installer also downloads about 2.1 GB (CUDA and cuDNN; skip it with `--no-gpu`) that makes stem separation and beat finding much faster. Without it everything still works on the processor. Stems run natively (htdemucs through ONNX Runtime); Meta's weights are downloaded the first time you split a track.

**Or build from source:**

```bash
git clone https://github.com/freedomfirst26/sholto.git
cd sholto
bash install.sh
dotnet run -c Release --project src/Sholto.Host
```

More options, what gets installed, and how to check it all works: [docs/install.md](docs/install.md).

## Bring your own AI

![A chat with an assistant beside Sholto's two decks. "What goes with this one?" is answered with three songs from the library; "Midnight Circuit. Load it on deck 2 and sync it" puts it on deck 2 at 128; "Put a hot cue on the drop and call it Drop" adds hot cue 1, named Drop](pictures/own-ai.webp)

Ask in plain words, and the assistant you already use does it in the Sholto you have open. You choose the songs and you play them. It works the app, not your controller, and it can't hear the music. Nothing connects until you connect it, and a switch in Settings turns it off. [What to ask, and how to connect yours](docs/bring-your-own-ai.md).

## Make it yours

![The same track list and deck in six themes, each named on its own accent colour: The Birthday Massacre (pink on purple), Silence Groove (gold on navy), The Prodigy (neon green on grey), Aphex Twin (orange on teal), Serato (blue on grey) and Dimmu Borgir (red on black)](pictures/themes-montage.webp)

Six of the eleven themes. Each recolours the track list, the selected row, the key chips and the decks; the waveform keeps its colours. Or [write your own](docs/themes.md).

![The Layout Wizard trying on all eleven themes, one after another: the panel and the track list behind it change colour each time](pictures/theme-tryon.webp)

Try every theme on the whole app before you keep it: **Settings ▸ Layout Wizard…**

## The 3-BAND waveform

![A track in the 3-BAND waveform: blue kicks with hard fronts, amber mids, white highs](pictures/waveform-3band.webp)

Rekordbox's 3-BAND: bass blue, mids amber, highs white, every kick a blue block with a hard front. [More](docs/waveforms.md).

## Magnalock: beats that snap together

![Two tracks on the same downbeat: the phase meter centred and the chain closed on a green disc between the decks](pictures/magnet-snap.webp)

Bring two tracks close and the jog wheel holds on the beat; let go and they lock. Nothing to arm, and one click on the chain between the decks turns it off. That is **Magnalock**. [How it works](docs/deck.md#magnalock).

**Known limitation.** Sholto's beat grids assume a constant tempo: each track gets one BPM, fitted as a straight line through its beats. Sync (Magnalock and BEAT SYNC) matches tempo and beat phase once. Once locked, the decks stay together until you take one back, but the grid itself is one tempo, so electronic tracks produced to a fixed grid stay locked. Tracks with a live drummer (disco, funk, rock) wander in tempo and will drift, and need nudging by hand. Rekordbox handles these with a "dynamic" beat grid; Sholto has no equivalent yet.

## Stems on the EQ knobs

![Deck 1 with SHIFT held: turning HI fades the vocals out and back, turning LOW fades the drums out and back, and the chips under the disc follow](pictures/stem-eq.webp)

Every track is split into vocals, instrumental and drums. Hold **SHIFT** and the deck's EQ knobs become stem faders: HI rides the vocals, MID the instrumental, LOW the drums. Centre is full level, all the way left is silent. [Stems](docs/deck.md#stems).

## Vocal clash warning

![Both decks playing, their vocals about to overlap: the stretch hatched in red on both waveforms, and a red "VOCAL CLASH IN 2 BARS" badge between the decks](pictures/vocal-clash.webp)

Two vocals about to sing over each other? Sholto hatches the stretch in red on both waveforms and counts the bars down to it. It only warns when you can hear both singers, so drop one vocal and the warning clears. [Vocal clash](docs/deck.md#vocal-clash).

## Your controller, drawn on screen

![The controller guide — the DDJ-FLX4 drawn on screen with the jog wheel selected, and a panel explaining every way of using it](pictures/sholto-faceplate.webp)

Plug in a **Pioneer DDJ-FLX4** <img src="pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> and it just works. Click any control, or press it on the real thing, to see what it does.

Got **another Pioneer, a Hercules or a Numark controller** <img src="pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental">? Seventeen can be tried. They have no drawing yet, and parts may not work. [Try it and tell us what happens](docs/devices.md).

## And the rest

Beat, tempo and key detection · stem separation, built in (drop the vocal, keep the drums) ·
vocal clash warnings between the decks ·
[search](docs/search.md) by name, initials, BPM, key, tag or crate · key lock, loops, EQ, filter, headphone cue · mp3, FLAC,
WAV, AIFF and M4A. **[Everything Sholto does →](docs/features.md)**

Runs on **Linux** (64-bit). Made for the **DDJ-FLX4** <img src="pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported">. **Seventeen more controllers** from Pioneer, Hercules and Numark <img src="pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> may work in part. [Supported devices](docs/devices.md).

## Documentation

[The guide](docs/README.md) — every part of the screen and every key ·
[Features](docs/features.md) · [Install](docs/install.md) · [Supported devices](docs/devices.md) · [Themes](docs/themes.md) ·
[Waveforms](docs/waveforms.md) · [Decks](docs/deck.md) · [Library](docs/library.md) ·
[What's new](CHANGELOG.md)

## Licence

From v1.4.0 Sholto is free and open source under the
[GNU GPL, version 3 or later](LICENSE) (GPL-3.0-or-later), and **free for everyone**,
including paid gigs, streaming, teaching, and clubs or bars running it for their DJs.
If you want to ship it, or something built from it, without following the GPL, a
commercial licence is available: open a GitHub issue or discussion titled "Commercial licence" at
<https://github.com/freedomfirst26/sholto/issues>. Earlier releases keep the licence they
shipped with (v1.1.0 to v1.3.0: PolyForm Shield 1.0.0; v0.1.0 and v0.2.0: PolyForm Noncommercial 1.0.0 with a free grant for
individuals; v0.3.0 and v1.0.0: Business Source License 1.1). Copyright notice: [NOTICE](NOTICE). In plain words:
[docs/license.md](docs/license.md). Name and logo: [TRADEMARKS.md](TRADEMARKS.md). Beats are found by [Beat This!](https://github.com/CPJKU/beat_this) (Foscarin, Schlüter and Widmer, ISMIR 2024), whose code and
model weights are MIT, so paid gigs are fine. Sholto runs it inside the app with its own C# code and the MIT-licensed weights. Third-party components and their licences:
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

---

For developers: [code layout, building and contributing](docs/developers.md).
