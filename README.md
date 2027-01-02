<img src="pictures/sholto-icon.svg" width="96" align="right" alt="Sholto"/>

# Sholto

**A free DJ app for Linux, made for the Pioneer DDJ-FLX4.**

Plug in your FLX4 and mix your own music. Sholto splits your tracks into vocals, instrumental and drums, puts them on your EQ knobs, and warns you before two vocals clash.

[**Install**](#install) · [**See it in action**](https://freedomfirst26.github.io/sholto/) · [What it doesn't do yet](#what-it-doesnt-do-yet)

Ubuntu, Mint, Pop!_OS or Debian, 64-bit · You need a controller to mix · Free and open source, paid gigs included

## A new way to work the decks

Tell your decks what to do in plain words. See two vocals about to clash, bars before you hear it. Then drop one singer out with a single knob. Sholto is pioneering new ways to mix, and they're free.

### Talk to your decks

![A chat with an assistant beside Sholto's two decks. "What goes with this one?" is answered with three songs from the library; "Midnight Circuit. Load it on deck 2 and sync it" puts it on deck 2 at 128; "Put a hot cue on the drop and call it Drop" adds hot cue 1, named Drop](pictures/own-ai.webp)

"Load Midnight Circuit on deck 2 and sync it." "Put a hot cue on the drop." Say what you want in plain words and it happens on your decks.

You pick the songs and you do the mixing. It doesn't make music. Bring your own AI: it works through an assistant you already use, like Claude Code. It's optional: Sholto has none built in, nothing connects until you connect it, and a switch in Settings turns it off. [What you can ask, and how to set it up](docs/bring-your-own-ai.md)

### A warning before two vocals clash

![Both decks playing, their vocals about to overlap: the stretch hatched in red on both waveforms, and a red "VOCAL CLASH IN 2 BARS" badge between the decks](pictures/vocal-clash.webp)

*Two bars until both singers come in. Made-up songs.*

You've got a vocal running and the next track is about to start singing too. Sholto marks that stretch in red on both waveforms and counts the bars down to it. Hold SHIFT and turn down the top EQ knob (HI) on one deck: its vocal drops out, the beat keeps going, and the warning clears.

It needs both tracks split into stems first, so load tonight's tracks once at home. [How it works](docs/deck.md#vocal-clash)

### Stems on your EQ knobs

![SHIFT held: HI fades the vocals, LOW fades the drums](pictures/stem-eq.webp)

Hold SHIFT and the EQ knobs fade the vocals, the instrumental and the drums. Or mute and solo them on the SAMPLER pads. They're made from the files you already own, on your own computer. The first split takes seconds on an NVIDIA card, or up to a few minutes without one. After that they load straight away. [Stems](docs/deck.md#stems)

## Find the next track

![Search results beside a song in 8A at 128: three songs with a green bar fit it, one in 11A has a grey bar and clashes](pictures/search-ranked.webp)

*Green fits the song on the other deck. Grey clashes.*

Press Space. Your library is already sorted by what fits the other deck, by key and tempo: green fits, amber is usable, grey clashes. Type a name, or just the initials, and narrow it by BPM, key, tag or crate. You choose. [Search](docs/search.md)

- **Crates, tags and stars.** Group tracks into crates, label them with tags and rate them out of five.
- **Set lists.** Pick your songs, put them in order and mark where each one comes in and goes out. You set the list up through your own assistant, then drag songs and change joins by hand. On the night you load, queue and mix every one.

## Bring it in

### See the drop coming

![A song drawn as coloured sections: build, drop, break, outro](pictures/waveform-sections.webp)

The **section map** lays the whole song out above the waveform: intro, build, drop, break, each with its length in bars, and phrase lines every 8, 16 and 32. The same colours run along the top of the waveform, so you watch the drop roll towards you. The **3-BAND waveform** under it is blue for bass, amber for mids and white for highs, so every kick stands out.

<table>
<thead>
<tr>
<th width="50%">Start on the phrase</th>
<th width="50%">Magnalock and BEAT SYNC</th>
</tr>
</thead>
<tbody>
<tr>
<td><img src="pictures/phrase-start.webp" alt="Deck 2 has just come in on deck 1's phrase: IN and OUT markers on the waveforms, the mix between them shaded pink, and OUT in 4 bars counting down between the decks"></td>
<td><img src="pictures/magnalock.webp" alt="Two decks on the same downbeat, the chain between them closed on a green disc"></td>
</tr>
<tr>
<td>Press SHIFT + PLAY and the next track starts on the phrase, in time. IN and OUT markers count down your mix. The faders are yours.</td>
<td>Bring two tracks close and the beats snap together, or press BEAT SYNC to lock them. Rather do it by hand? Click the chain and it stays out of your way.</td>
</tr>
</tbody>
</table>

- **Key lock.** Move the tempo and the track stays in its key, so the singer still sounds like the singer.
- **Auto gain.** Loud masters and quiet ones play at the same loudness, so you don't ride TRIM on each new track.

## Play with it

### Your FLX4, drawn on screen

![The DDJ-FLX4 on screen with the jog wheel selected and its uses listed](pictures/sholto-faceplate.webp)

Plug it in and it works. Not sure what a button does? Open the guide and press it: Sholto lights it up and tells you, SHIFT moves included, and your decks stay as they are. Got a different controller? [Seventeen more are experimental](#controllers).

### Cues and loops that stay with the track

![Deck 1 with hot cues, memory cues and a running loop on the waveform, and the list of them slid out on the right, with names and colours](pictures/memory-cues.webp)

- **Hot cues.** Eight a track, on the pads. Name them and colour them in the list that slides out of the deck. Each pad plays on, or plays only while you hold it.
- **Memory cues.** Mark as many spots as you like and jump between them.
- **Loops.** Loop on the beat and halve or double it, or set your own with LOOP IN and LOOP OUT. Save the good ones with the track.

### Scratch and backspin

![A backspin on deck 1: the platter spins back, the waveform rewinds and the track plays on](pictures/backspin.webp)

The sound follows your hand on the jog wheel, like vinyl. Spin it back and the music rewinds as far as your hand did.

- **EQ, filter and headphone cue.** Three EQ bands that cut to silence, a filter knob, and headphones to check the next track, on each deck.
- **Seven pad effects.** Echo, crush, roll, trans, reverb, flanger and filter, on the FLX4's PAD FX1 page. Hold the pad, let go and it ends.

## Keep it safe

- **No loading accidents.** Sholto asks before you replace a playing song. Loaded the wrong one? Ctrl + Z within 10 seconds puts the last track back, paused where it was.
- **Problem reports.** If something goes wrong, Settings ▸ Save a problem report… puts the logs in one zip for you to send. Nothing is sent by itself.
- **Record your mix.** One click records it to a WAV file, in your Music folder or a folder you choose.<br><br>![The top bar while recording: the red record dot and 1:02:03 recorded](pictures/record-mix.webp)

## Also in there

- **Beat, tempo and key.** Finds the BPM, downbeats and key (with Camelot code) of every track, on your own computer.
- **Your files.** Plays mp3, FLAC, WAV, AIFF, M4A and AAC.
- **Guided tour.** Shows you each part of the screen and lets you try the moves. Replay it any time with F1.

[Everything Sholto does](docs/features.md)

### Themes

Eleven colour themes. Try any of them on the whole app in the Layout Wizard before you keep it. The little waveform on each picture is the theme’s preview: on your decks the 3-BAND waveform keeps its blue, amber and white. Or [write your own](docs/themes.md).

<table>
<tr>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-classic.webp" alt="Classic theme colours"><br><sub>Classic</sub></td>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-serato.webp" alt="Serato theme colours"><br><sub>Serato</sub></td>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-front-line-assembly.webp" alt="Front Line Assembly theme colours"><br><sub>Front Line Assembly</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-silence-groove.webp" alt="Silence Groove theme colours"><br><sub>Silence Groove</sub></td>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-jeremy-soule.webp" alt="Jeremy Soule theme colours"><br><sub>Jeremy Soule</sub></td>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-type-o-negative.webp" alt="Type O Negative theme colours"><br><sub>Type O Negative</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-birthday-massacre.webp" alt="The Birthday Massacre theme colours"><br><sub>The Birthday Massacre</sub></td>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-pantera.webp" alt="Pantera theme colours"><br><sub>Pantera</sub></td>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-dimmu-borgir.webp" alt="Dimmu Borgir theme colours"><br><sub>Dimmu Borgir</sub></td>
</tr>
<tr>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-aphex-twin.webp" alt="Aphex Twin theme colours"><br><sub>Aphex Twin</sub></td>
<td align="center" valign="top" width="33%"><img src="pictures/theme-list-prodigy.webp" alt="The Prodigy theme colours"><br><sub>The Prodigy</sub></td>
<td></td>
</tr>
</table>

## Install

**You need:** 64-bit Linux (Ubuntu, Mint, Pop!_OS or Debian).

**One command** — downloads the latest release into `~/sholto`, installs the tools it
needs (asks for your password once), adds Sholto to your app menu and starts it.
Run it again to update.

```bash
curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash
```

It downloads about 450 MB and asks for your password once, to install ffmpeg and a few libraries. If you have an NVIDIA card it also fetches about 2.1 GB to make stems faster; add `-s -- --no-gpu` after `bash` to skip that. Stems take about 175 MB of disk per track. Want to read the script first? [Here it is](get-sholto.sh).

More options, what gets installed, and how to check it all works: [docs/install.md](docs/install.md).

## What it doesn't do yet

- **Mix without a controller.** There are no faders, EQ or stem controls on screen.
- **Follow a live drummer.** Each track gets one steady tempo, so disco, funk and rock can drift.
- **Read your rekordbox library.** Your files come across. Your cues and playlists don't.
- **Run on Windows or Mac.** Linux only.

## Controllers

| Controller | Status |
|---|---|
| **Pioneer DDJ-FLX4** | <img src="pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> |
| **Pioneer** DDJ-400, 200, 800, 1000, 1000SRT, FLX6, FLX10, SB3, SR2, SX3 | <img src="pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> |
| **Hercules** Inpulse 200, 300, 500, Starlight | <img src="pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> |
| **Numark** Mixtrack Pro FX, Mixtrack Platinum FX, Party Mix | <img src="pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> |

Experimental means nobody has confirmed it on a real unit yet.
[What works on each, and how to test yours](docs/devices.md).

## Testers wanted

**Got a Pioneer DDJ-FLX4 and a Linux computer?** Install Sholto, mix two of your own songs, and
[tell us what worked and what got in the way](https://github.com/freedomfirst26/sholto/issues/new?template=tester.yml). Ten minutes is plenty, and "I got stuck installing it" is just as useful.

Have a different controller? Only the FLX4 is confirmed on a real unit; 17 others are in the download as experimental and need testers. [Tell us which one you have](https://github.com/freedomfirst26/sholto/issues/new?template=tester.yml) so we know what to test next.

## Documentation

[The guide](docs/README.md) — every part of the screen and every key ·
[Features](docs/features.md) · [Install](docs/install.md) · [Supported devices](docs/devices.md) · [Themes](docs/themes.md) ·
[Waveforms](docs/waveforms.md) · [Decks](docs/deck.md) · [Library](docs/library.md) ·
[What's new](CHANGELOG.md)

## How it's made

Sholto is made by a DJ, with a lot of help from AI coding tools, and the FLX4 support is checked on a real FLX4. The code is all here to read.

## Licence

From v1.4.0 Sholto is free and open source under the
[GNU GPL, version 3 or later](LICENSE) (GPL-3.0-or-later), and **free for everyone**,
including paid gigs, streaming, teaching, and clubs or bars running it for their DJs.
In plain words:
[docs/license.md](docs/license.md). Name and logo: [TRADEMARKS.md](TRADEMARKS.md). Third-party components and their licences:
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

---

For developers: [code layout, building and contributing](docs/developers.md).
