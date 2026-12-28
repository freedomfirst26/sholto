# Installing Sholto

Sholto runs on **64-bit Linux**. The
installers support **Ubuntu, Mint, Pop!_OS and Debian**.

Made for the Pioneer DDJ-FLX4 <img src="../pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported">. [Seventeen more from Pioneer, Hercules and Numark](ddj-400.md) <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> may work in part.
[Supported devices](devices.md) says what to expect from each.

- [Linux](#linux) — three ways to get it. Pick one.
- [Run it](#run-it) — how to start Sholto after it is installed.

One program, **`sholto-setup`**, does the installing: it downloads Sholto, installs the
tools it needs, installs the GPU pack on a PC with an NVIDIA card, adds Sholto to your app menu and checks it all works. It comes in
every download, next to the `Sholto` program.

## Linux

Install first (pick one option), then see [Run it](#run-it).

### Option 1 — one command (easiest)

```bash
curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash
```

That fetches `sholto-setup`, which downloads the latest release into `~/sholto`, installs the runtime
tools it needs (ffmpeg and a couple of system libraries — it will ask for your password once), adds
Sholto to your app menu, and launches it. Run the same command again later to update; if you already have
the latest release it only re-checks the app-menu entry. It will not replace Sholto while Sholto is open:
close it first. Set `SHOLTO_DIR=/somewhere` to install elsewhere, or add `--no-run` to install
without launching:

```bash
curl -fsSL https://raw.githubusercontent.com/freedomfirst26/sholto/main/get-sholto.sh | bash -s -- --no-run
```

Prefer to see what you're running first? Download the script, read it (it is a few lines that fetch
`sholto-setup` and start it), then `bash get-sholto.sh`.

### Option 2 — download the release yourself

The binary is **self-contained — you don't need .NET installed.**

1. Download `sholto-vX.Y.Z-linux-x64.tar.gz` from the
   [**latest release**](https://github.com/freedomfirst26/sholto/releases/latest).
2. Unpack it into a folder of its own — the archive has no top-level folder, so
   make one:

   ```bash
   mkdir -p ~/sholto
   tar -xzf ~/Downloads/sholto-*-linux-x64.tar.gz -C ~/sholto
   ```

3. Install the runtime tools once (asks for your password):

   ```bash
   cd ~/sholto
   ./sholto-setup
   ```

4. Run it:

   ```bash
   ./Sholto
   ```

Run `./sholto-setup` again any time to re-check the tools. Its options:

| Command | What it does |
|---|---|
| `./sholto-setup` | Installs the runtime tools, and the GPU pack if it finds an NVIDIA driver 580 or newer, for the Sholto in this folder. |
| `./sholto-setup verify` | Runs the checks for real and says what is broken (see [Checking they actually work](#checking-they-actually-work)). |
| `./sholto-setup install` | Downloads the latest release into `~/sholto` (or `$SHOLTO_DIR`), installs the tools, adds the app-menu entry and starts Sholto. Add `--tag vX.Y.Z` for a particular release. |
| `./sholto-setup check-pins` | Downloads every GPU pack file and checks it against its pinned checksum; installs nothing. |
| `--no-gpu` | Skips the GPU pack. |
| `--no-stems` | With `verify`: broken stem separation is reported but does not count as a failure. |
| `--yes` | Never asks a question (and never runs `sudo` for the real-time group; it prints the command instead). |
| `--no-run` | Installs without starting Sholto. |
| `--dir PATH` | Uses that folder instead of `~/sholto`; the `SHOLTO_DIR` variable does the same. |

**Real-time audio.** For the music to hold up while the computer is busy, PipeWire's
audio threads need real-time priority, which on Ubuntu and Debian means being in the
`pipewire` group (other distros use `audio` or `realtime`; the installer reads the right
one from PipeWire's limits file). `sholto-setup` checks this and, if you are not in
the group, explains it and asks before running `sudo usermod -aG <group> $USER`. Log out
and back in afterwards. With `--yes` (or in CI, or with no terminal) it only prints the
command and never runs sudo. `./sholto-setup verify` reports it too, and
Sholto's system report (the status dot) has a **Real-time audio** line with the exact command.

The archive holds the `Sholto` program, `sholto-setup` (the installer), `sholto-stems` (the stem
separator), `sholto-mcp` (what an AI assistant starts to reach Sholto), the `models/` folder, `README.md`, `LICENSE`, `NOTICE`, `TRADEMARKS.md`,
`THIRD-PARTY-NOTICES.md`, `docs/license.md` and `sholto.png` (the app-menu icon). It also holds `libsholto_engine.so`,
an [experimental sound engine](#the-experimental-rust-sound-engine) that is off unless you ask for it.

### Option 3 — build from source

```bash
git clone https://github.com/freedomfirst26/sholto.git
cd sholto
bash install.sh
dotnet run -c Release --project src/Sholto.Host
```

`install.sh` installs .NET, builds Sholto, its stem separator and `sholto-setup` into
`dist/linux-x64`, then hands over to `sholto-setup` for everything else. It is safe to re-run and
works on modern Ubuntu, Mint, Pop!_OS, and Debian. If Rust is already on your computer it also builds the
experimental sound engine below; if not, it says so and carries on.

#### The experimental Rust sound engine

Sholto has a second sound engine, written in the Rust programming language. It is **experimental** and **off by
default**: Sholto plays through its built-in engine, as always, and you need to do nothing.

- The release download already holds it. Building from source makes it only if Rust is installed
  (get it from <https://rustup.rs>), and `install.sh` puts it in `dist/linux-x64`, beside the `Sholto` it built there.
- To try it, turn on **Settings ▸ Rust sound engine (experimental)** and restart Sholto, or start Sholto from a terminal with the setting in front, for example
  `SHOLTO_AUDIO_ENGINE=native ~/sholto/Sholto` (from source: `SHOLTO_AUDIO_ENGINE=native dist/linux-x64/Sholto`).
  Start it without the setting to go back.
- With the file `libsholto_engine.so` missing or deleted, Sholto uses the built-in engine.

## Run it

Open **Sholto** from your app menu (added by the one-command install), or run this in a terminal:

```bash
~/sholto/Sholto
```

If you installed elsewhere, use that folder instead (`$SHOLTO_DIR/Sholto`).

## Connect an AI assistant (optional)

Sholto can take requests from an AI assistant on the same computer. For Claude Code, run this once, then start a new session:

```bash
claude mcp add --transport stdio --scope user sholto -- "$HOME/sholto/sholto-mcp"
```

- Installed Sholto somewhere else? Put that folder in place of `$HOME/sholto`.
- Registered a build from source before? Run `claude mcp remove --scope user sholto` first.

What to ask it, and how to switch it off: [Bring your own AI](bring-your-own-ai.md).

## First run

On startup Sholto scans your music folder (change it in **Settings → Music
folder…**). Highlight a track and press **1** or **2** on the keyboard, or
**LOAD 1** / **LOAD 2** on the controller, to load it onto a deck. See
[the guide](README.md) for everything on screen.

**Your controller** — a **Pioneer DDJ-FLX4** <img src="../pictures/chip-supported.svg" height="20" align="absmiddle" alt="Supported"> is picked up automatically when you
plug it in; a green dot in the top bar means it's connected (red means reconnect
the USB), and it reconnects on its own if it drops. Mixing needs a controller: without one, the
mouse and keyboard search, load, play, set cues and loop, but there are no on-screen faders,
crossfader, EQ, filter, stem levels or pad effects yet.

**Seventeen more controllers** from Pioneer, Hercules and Numark <img src="../pictures/chip-experimental.svg" height="20" align="absmiddle" alt="Experimental"> — built from the maker's published MIDI list or from the numbers in
Mixxx's mapping, not yet confirmed on a real unit. See
[ddj-400.md](ddj-400.md) before you plug one in. Any other controller doesn't work: [Supported devices](devices.md).

**Logs** — Sholto keeps a log of each day in `~/.local/share/sholto/logs/sholto-<date>.log`
(the last 14 days are kept), beside a `crash-<date>.log` for any day it crashed. If Sholto closes by itself
without a word, start it again: it then writes down what it found out about the crash. A small
`errors-….log` beside them belongs to the Sholto that is running now.

**Reporting a problem** — choose **Settings ▸ Save a problem report…**. Sholto puts the recent logs, the crash
logs and a short description of your computer in one zip in your Downloads folder (your home folder if there is none).
Your user name and home folder are replaced, and your library, cues and music files stay out, but **the names of
tracks and folders you used are in the logs**. Nothing is sent: open an issue at
<https://github.com/freedomfirst26/sholto/issues> and drag the zip into it. Issues are public.

## What it needs

`sholto-setup` installs all of this for you, on Ubuntu / Mint / Pop!_OS / Debian (through
`apt`). On another Linux distro, install the equivalents:

**Required**
- **ffmpeg** — decodes your audio for playback, the beat detector and stems, keeping the
  top end of 44.1 kHz files intact. Without it M4A/AAC files won't load, and MP3, WAV, AIFF
  and FLAC fall back to built-in decoders that soften the highest treble slightly.
- **.NET 10** — only to build and run Sholto from source (`install.sh` installs it). The prebuilt
  download does not need it.
- **The beat model** (built in) — Sholto finds beats itself, with no extra program to
  install. It uses the trained Beat This! model, which is MIT-licensed, so it's fine
  at paid gigs. The model file (about 81 MB) comes in the `models/` folder of the
  release download. If it's missing, Sholto downloads it the first time you analyse a
  track and checks it; with no internet the system report says so. To fetch it by hand,
  run `just beat-model` or save `beat-this-final0.sbm` from the `models-v1` release
  into `~/.local/share/sholto/models`.
- Being in the PipeWire real-time group (see **Real-time audio** above), so
  the sound doesn't drop out under load. Not required to run; the installer offers it.
- Nothing new for the experimental Rust sound engine: it uses the same sound system as the rest of Sholto.
- A normal **Linux desktop** (X11 or Wayland) and a working **sound system**
  (PipeWire, PulseAudio, or ALSA).

**Optional** — Sholto runs fine without these, you just lose that one feature:
- **The GPU pack** — on a PC with an NVIDIA graphics card (driver 580 or newer), about 2 GB
  of NVIDIA's CUDA libraries that make stem separation several times faster than on the
  processor. It also speeds up beat detection about 15x. Without it Sholto still separates stems
  and finds beats, on the processor. `sholto-setup` installs it by itself when it finds an NVIDIA driver 580
  or newer (it does not ask), into `~/.local/share/sholto/gpu`; it checks every file it downloads, and leaves
  a pack you already have alone if a download fails. `--no-gpu` skips it.
- **Rust** — only when building from source. Without it you do not get the
  [experimental sound engine](#the-experimental-rust-sound-engine), and nothing else changes.
  `sholto-setup` does not install it.

**Stem separation is built in** — no extra program to install. The first time Sholto separates a
track it downloads Meta's htdemucs weights (84 MB) from Meta's own server and prepares them on
your computer; after that it works offline. Sholto does not host or bundle those weights.

### Checking they actually work

Run `./sholto-setup verify` in the Sholto folder (or
`bash install.sh --verify` from source) and Sholto will run the stem separator for real on a short
test clip, rather than just checking the program is there. It tells you if it is broken and what you
lose without it, whether you are in the real-time group, and whether the GPU pack is installed. Add
`--no-stems` if you have chosen to run without stems.

## What Sholto is built on

Sholto doesn't try to invent beat detection or stem separation from scratch —
those are hard research problems, and there are people who have spent careers on
them. It stands on their work and concentrates on being a good instrument to play.

Two very different kinds of borrowing are going on here, and the difference
matters.

**Beat detection and stem separation** are built into Sholto: it runs the Beat This! network (see below) inside the app, and the Demucs network through its own bundled stem separator, so there is no beat or stem program to install.

**Programs Sholto runs** — separate applications that Sholto starts, hands a file
to, and waits for. They are installed alongside Sholto rather than inside it. If
one is missing or broken, Sholto keeps working and you lose only that feature.

| Program | What it does for you | Without it |
|---|---|---|
| **ffmpeg** | The universal audio translator. Turns every file (and the stems) into something Sholto can play, with the treble intact, and prepares audio for the beat detector. | M4A/AAC files won't load; other formats use built-in decoders with slightly softer treble. |

**Libraries built into Sholto** — code compiled into the app itself. You never
install these separately; they arrive with it.

| Library | What it does for you |
|---|---|
| **Avalonia** | Draws the entire interface — decks, waveforms, library, every control. It's what lets Sholto look the same on any Linux desktop. |
| **SoundFlow** | Pushes audio out to your speakers, and is what makes the pitch and tempo changes sound right rather than chipmunky. |
| **NAudio** + **NLayer** | Read WAV, FLAC and MP3 files and turn them into the samples the decks play. |
| **z440.atl.core** | Reads the artist, title, album and artwork embedded in your files, so the library list isn't just filenames. |
| **SQLite** + **Entity Framework Core** | Remember everything between sessions — your analysed tracks, cue points, crates, tags and ratings. |
| **Demucs (htdemucs)** + **ONNX Runtime** | Splits a finished track back into four separate recordings — drums, bass, vocals, everything else — so you can drop the vocal out of one track while keeping its drums. Sholto's own code runs the network; the weights are Meta's and are downloaded on your computer, never bundled. Credit: Rouard, Massa and Défossez, Hybrid Transformers for Music Source Separation (ICASSP 2023), https://github.com/adefossez/demucs. |
| **Beat This!** (model weights) | Listens to a track and works out where every beat and every bar starts, the foundation sync, looping, the grid on the waveform and quantised cues stand on. Sholto's own C# code runs the network; the trained weights are the authors' (MIT). Credit: Francesco Foscarin, Jan Schlüter and Gerhard Widmer, Beat This! (ISMIR 2024), https://github.com/CPJKU/beat_this. |

**A note for anyone licensing Sholto commercially.** The programs in the first
table are deliberately kept at arm's length — Sholto launches them as separate
processes and talks to them through files and command output. None of their code
is linked into Sholto. See [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).
Beat This!, which finds the beats, is MIT-licensed for both its code and its trained
model; Sholto ships its own C# implementation of the network together with the
converted weights and the MIT licence text.
