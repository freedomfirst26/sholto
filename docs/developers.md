# For developers

Building, reading or changing the source. If you only want to play, start at
[install.md](install.md) instead.

- **Build from source:** see [install.md](install.md#option-3--build-from-source).
- **Contributing** (licensing of contributions, the DCO, third-party code,
  trademark): [CONTRIBUTING.md](../CONTRIBUTING.md).
- **What changed in each release:** [CHANGELOG.md](../CHANGELOG.md).
- **Third-party licences:** [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).
- **Writing your own theme** (the JSON format): [themes.md](themes.md#writing-your-own).

## How the code is laid out

For the layer map, per-layer pages and the diagram, see [architecture/README.md](architecture/README.md).

Only useful if you're reading or building the source. Sholto is one app split into
twenty-four projects under `src/` (plus two development tools under `tools/` and the test projects
under `tests/`), and the split is deliberate: the projects at the bottom of the layer map
know nothing about the ones above them, so you can change the look of the app without
touching how it sounds, and change how it sounds without touching what it knows about
a track. The dependency rules and the layer map are in
[architecture/README.md](architecture/README.md).

| Project | What lives there |
|---|---|
| `src/Sholto.Interface.MainUI` | Everything you see. Views and view models, the custom-drawn waveform and minimap, and themes. It is a library: the exe that wires everything together is `Sholto.Host`. No audio processing and no analysis maths lives here. |
| `src/Sholto.App.Audio` | Everything you hear. The decks, the mixer, EQ, filter, echo and beat-repeat, loops, tempo and pitch, stem muting, headphone cue routing, and the file decoders that turn mp3/FLAC/WAV/AIFF/M4A into 48 kHz stereo samples. It owns the audio engine and the audio thread, and knows nothing about windows, view models or themes. |
| `src/Sholto.App.Audio.Native` | The C# side of the sound engine: loads the library and stands in for the decks and the output. |
| `src/Sholto.App.Analysis` | What a track *is*: waveform peaks, beatgrid and BPM, musical key, song sections, vocal regions, stem descriptions — plus the interfaces through which those results get cached, stored and computed. Pure computation and plain types. It never plays audio, never draws, and never opens the database itself. |
| `src/Sholto.App.Storage` | The database. SQLite and EF Core: the schema, its migrations, and the tables behind analysed tracks, crates, tags, markers, BPM and grid overrides, and settings. This is the disk — the saved copy of everything — not the music collection. |
| `src/Sholto.App.Library` | The music collection on your filesystem. Walking your music folder, reading the artist and title tags out of each file, and free-text search across the result. It never touches the database; a scan produces tracks, and the App decides what to persist. |
| `src/Sholto.Interface.Controller` | The physical controller. MIDI in and out over ALSA, the DDJ-FLX4 button and knob mapping, the LEDs, and the recognizer that turns a raw press into a named gesture like "hold shift and turn the jog". The rest of the app talks to it in gesture names and never sees a note number. |
| `src/Sholto.Interface.Faceplate` | The controller guide drawn on screen — the picture of the device, the chips, and the JSON that describes what every control does. It describes; it never decides. Pressing something on the real unit is resolved by `Sholto.Interface.Controller`, and the two are joined only by the gesture's name. |
| `src/Sholto.App.Dsp` | Signal-processing primitives shared by analysis and playback: the low/mid/high crossover frequencies, and the constant-power crossfade curve used when mixing between decks. The crossover frequencies live here so the colours on the waveform can never drift away from what the EQ knobs actually cut. |
| `src/Sholto.App.ExternalTools` | The arm's-length boundary to the stem worker (shipped beside Sholto): finding it and ffmpeg, starting it, following its progress, and reporting what came back. The audio engine starts ffmpeg and the PipeWire tools itself. |
| `src/Sholto.Host` | The exe (assembly `Sholto`) and the composition root: startup, the stack factories that build and wire every other project once, options and crash logging. The only shipped project that references both the core and the interfaces. |
| `src/Sholto.App` | The headless core: decks, command handlers, mixer, library session, Glance search, cue routing and lifecycle. The source of truth for domain state; it uses no UI toolkit. |
| `src/Sholto.Data` | The bus: Commands, Queries, Events, `DataBus` and the contracts for the app thread, frame clock and logging. Records, enums and interfaces only; it references nothing. |
| `src/Sholto.Music` | Music rules shared by the core and the interfaces: beats in a bar, bars and beats to seconds and back, steps apart on the Camelot wheel. Pure and stateless; it references nothing. |
| `src/Sholto.App.Settings` | The settings store interface and keys. It is implemented in `Sholto.App.Storage`. |
| `src/Sholto.App.BeatTracking` | The in-process beat tracker: a C# implementation of the Beat This! network, using ONNX Runtime on CUDA when the GPU pack loads. |
| `src/Sholto.Interface.Keyboard` | Keyboard input: key gestures and their translation to Commands. |
| `src/Sholto.Interface.Controller.Mappings` | The gesture-to-Command mapping tables for the controller, one folder per device: `DdjFlx4/`, and the experimental ones, never tried on a real unit. Those are each an options class of MIDI numbers for one mapping per maker (`PioneerDdj/`, `HerculesDj/`, `NumarkDj/`), so a new unit of one of them usually needs no new logic. Each options class says where its numbers come from. Mixxx is GPL: read its files for the numbers only, and copy nothing from them. `Shared/` holds the pieces all of them use. With several plugged in, the first in `ControllerMappingCatalog` is used. |
| `src/Sholto.Interface.Faceplate.Devices` | One folder per supported controller: its guide JSON, its on-screen layout and its faceplate class. |
| `src/Sholto.Interface.Mcp` | The optional MCP adapter: tool calls from Claude Code arrive on a per-user Unix socket and become Commands and Queries. On by default; see [below](#driving-sholto-from-claude-code-mcp). |
| `src/Sholto.StemWorker` | The `sholto-stems` executable: htdemucs stem separation through ONNX Runtime, run as its own process. |
| `src/Sholto.App.GpuPack` | The GPU pack's file list and folder, shared by the installer, the stem worker and the beat tracker. |
| `src/Sholto.App.Setup` | The installer's steps: system packages, the GPU pack, the app-menu entry and releases. |
| `src/Sholto.Setup` | The `sholto-setup` executable: the installer's command line. |
| `src/Sholto.McpBridge` | The `sholto-mcp` executable, in the release archive beside the app. Claude Code starts it: it relays MCP tool calls to the running Sholto. `Sholto.Host` does not reference it. |
| `tools/Sholto.Interface.Bench` | **A development tool, not part of the app you install.** It renders the decks to a WAV file with no sound card and scripts a controller with no window, so things you could previously only judge by ear — audio dropping out, a backspin jolting — become numbers a test can check. |
| `tools/Sholto.Interface.MainUI.Harness` | **A development tool, not part of the app you install.** It drives the real window with no screen (keys, clicks, screenshots), so things you could previously only judge by eye become something a test can check. |

The line worth remembering: if it makes a sound, it belongs in `Sholto.App.Audio`; if it decides what the decks do, in
`Sholto.App`; if it shows you something or listens to you, in an interface; if it builds objects and plugs them into each
other, in `Sholto.Host`.


## The Rust sound engine

Sholto's sound engine lives in `native/`. Building the app needs no Rust: the built library is committed. How it fits:
[audio engine](architecture/audio-engine.md#the-sound-engine).

| Folder | What it is |
|---|---|
| `native/sholto-dsp` | All per-sample code. No allocator, no `unsafe`. |
| `native/sholto-engine` | The engine and its C interface; builds `libsholto_engine.so`. |
| `native/sholto-engine-cli` | Plays scenario scripts to WAV with no sound card and no .NET. |
| `native/probe` | `sholto-rt-probe`, which measures whether a PC can run the sound callback at a small buffer. Its own workspace; see [its README](../native/probe/README.md). |
| `native/vendor/miniaudio` | The sound card library, unmodified. |
| `native/test-harness` | The check that sound code does not allocate, included by tests. |

`just native` builds your own library and builds the app with it instead of the committed one; `just native-test` runs the format check,
the lints and the Rust tests. The toolchain is named in `rust-toolchain.toml`; CI and releases fix the exact version,
in `.github/workflows/ci.yml` and `.github/actions/setup-sholto/action.yml` (change them together).

The library that ships is built with cargo-zigbuild for C library (glibc) 2.31, so it loads on Ubuntu 20.04, Debian 11
and newer. CI fails if it needs anything newer. It is one file beside the Sholto program, and Sholto does not start
without it.

### Changing the engine: the committed library

`native/prebuilt/linux-x64/libsholto_engine.so` is the library that ships, and `native/prebuilt/engine.lock` holds its
SHA-256 and a hash of its Rust sources. After a change under `native/`, take the `libsholto_engine` artifact of a CI run
of your branch, put it in place of the committed file and write the lock:

```bash
gh workflow run ci.yml --repo freedomfirst26/sholto --ref <branch> -f build_only=true
gh run list --repo freedomfirst26/sholto --workflow ci.yml --branch <branch> --limit 3
gh run download <run-id> --repo freedomfirst26/sholto -n libsholto_engine -D native/prebuilt/linux-x64
python3 tools/dev/engine_lib.py update
```

CI's `native` job builds the sources again and requires the same bytes. A run also uploads `sholto-rt-probe`; how to run
the probe, with Sholto closed: [its README](../native/probe/README.md#run).

### Regenerating the C# declarations

The C# side calls the library through declarations in `NativeMethods.g.cs`, written from the Rust source by the
library's build script. Do not edit that file: change the Rust, build `native/`, and commit what the build wrote. CI
fails when the committed file differs from what a build writes.

### A change of sound

CI's `same-sound` job fails when the engine no longer makes the saved sound. See [the corpus](../tests/golden-corpus/README.md)
for how it works and what to update when a change of sound is meant.

## Cloud sessions

Builders can run in Claude Code cloud sessions (`claude --cloud`) instead of on the desktop. The committed `.claude/settings.json` runs `tools/cloud/setup.sh` at session start; outside a cloud session it does nothing. It installs the .NET 10 SDK and ffmpeg from the Ubuntu archive and fetches the beat model from the `models-v1` release, as CI does, and installs the Rust toolchain of `rust-toolchain.toml` if the image cannot run it. Not available there: a GPU, PipeWire (the Linux audio-priority and dropout tests need a real audio server), and any host outside the cloud environment's allowlist. The repo's `global.json` only picks the test runner and pins no SDK, so Ubuntu's SDK 10.0.1xx is accepted as is.

## On the maintainer's PC

Only for an agent or developer at the desktop, with a screen, the sound card and the controller.

- **Start it and keep its PID:** `src/Sholto.Host/bin/Debug/net10.0/Sholto & APP=$!`, later `kill $APP`. Another Sholto that is already running belongs to the DJ: leave it (`pgrep -af Sholto` shows them). `MSBuild.dll` and `VBCSCompiler` are the build server; leave those too.
- **Do not judge by an old build.** `just fresh` builds and then checks every project's dll against its source. `dotnet run --no-build` runs whatever is there.
- **A picture of the window**, wherever it is (it is often on the second monitor; the focused window is usually your terminal):

  ```bash
  IFS=, read x y w h <<< "$(wmctrl -lG | awk '/[[:space:]]Sholto$/{print $3","$4","$5","$6}')"
  ffmpeg -y -f x11grab -video_size ${w}x${h} -i :0.0+${x},${y} -frames:v 1 shot.png -loglevel error
  ```

  The MainUI harness needs no screen and is usually the better way ([below](#documentation-screenshots)).
- **Proof of sound:** with the controller connected, audio goes to the DDJ-FLX4. Record that sink's monitor (`pactl list sinks short`), not the default one.
- **Music folder not reachable** in the log: the drive is not mounted. `udisksctl mount -b /dev/sda2` needs no sudo.
- **Working notes** stay outside the repository, in Claude's home folder: `~/.claude/plans/sholto.md` for findings that outlive a branch, and one file per branch in `~/.claude/branches/` (what it changes, how to tell it is done, what was found, what is open).

## Personal details check

`tools/privacy/check_private_info.py` (Python, standard library only) stops personal details reaching this public repository. It looks for:

- private terms from the `SHOLTO_PRIVATE_TERMS` variable, one per line: any case, whole words, phone numbers compared on their digits;
- home folder paths such as `/home/<user>/` (placeholders like `/home/user` and `/home/runner` are fine), private keys, common access tokens, and email addresses other than noreply and example ones.

It reports the place and the kind of thing found and **never prints a match**. It runs in two places:

- **Claude Code**: a `PreToolUse` hook in `.claude/settings.json` blocks a command, file write, agent message or GitHub post that contains one. Commands that only read a home path are not blocked.
- **GitHub**: the `privacy` workflow checks each pull request's added lines, new file names, commit messages, title and body, using the repository secret of the same name.

Without the variable only the general patterns apply, and the workflow says so in a warning. It is a safety net, not a guarantee: it cannot see inside images or binary files.

```bash
python3 tools/privacy/check_private_info.py scan        # every tracked file
python3 -m unittest discover -s tools/privacy           # its tests
```

## Checks

| Run | It checks | Also run by |
|---|---|---|
| `dotnet test --project tests/Sholto.Architecture.Tests -c Release` (`just rules`) | the layers, the code conventions, the changelog's shape, and every link, path and type these documents name | the full suite, so CI |
| `python3 tools/ship/check_branch.py` (`just ready`) | a branch before its final push: up to date, no working papers, no co-author trailer, no personal details; and it asks about the changelog, the guide and pictures | nobody: run it |
| `python3 tools/dev/check_fresh.py` (`just fresh`) | that the build on disk is made from the source on disk | nobody: run it |
| `python3 site/check.py` | the website: links, weights, social cards, sitemap | CI |

A rule belongs in a check whenever a check can hold it; `CLAUDE.md` is read by every agent in every session and is for the
rest. A rule with old breaks gets a `ShrinkingBaseline`: the known ones are listed, a new one fails, and a fixed one has to
leave the list. Plant a break in the test itself, so it is known to bite.

## Feature flags

`{ "Features": { "RekordboxImport": true } }` in `~/.config/sholto/settings.json`, then a restart, turns on Settings ▸ Import rekordbox library… (off by default: not yet tried on a real library).

`{ "Features": { "Mcp": false } }` in the same file makes Sholto start with the AI assistant connection off (it is on by default). It is only the starting value: once the switch in Settings ▸ Settings… has been used, the switch decides. See the next section, and [Bring your own AI](bring-your-own-ai.md) for what a DJ does with it.

`{ "Features": { "SetLists": false } }` turns off set lists (on by default). Sets are built through an AI assistant, so the AI assistant switch must be on too (it is unless you turned it off). Following a set while you play needs the phrase transitions, which are on unless you turned them off. See [Set lists](#set-lists).

## Driving Sholto from Claude Code (MCP)

This is the technical reference. For what to ask, what stays with the DJ and privacy, see [Bring your own AI](bring-your-own-ai.md).

Claude Code can work the Sholto window that is open on your desktop: search the library, load, cue, play and mix, and read back what happened. It is on by default, with a switch in Settings ▸ Settings…. Two pieces make it work: an adapter inside Sholto that listens on a Unix socket (`src/Sholto.Interface.Mcp`), and `sholto-mcp` (`src/Sholto.McpBridge`), a small program Claude Code starts, which relays its requests to that socket. How a call runs inside the app: [Interface adapters](architecture/interface-adapters.md#runtime-flows).

### Setting it up

With an installed Sholto it is one command: see [Connect an AI assistant](install.md#connect-an-ai-assistant-optional). To work on the bridge itself, build your own:

1. Check that **AI assistant** is on in Settings ▸ Settings…. `queue_transition` and `start_set_list` are refused if `~/.config/sholto/settings.json` has `{ "Features": { "PhraseTransitions": false } }`, and the [set list](#set-lists) tools are gone with `"SetLists": false`.

2. Build the bridge, from the repo root. Keep it outside the repo: Claude Code leaves it running, and a running program in a build folder makes builds stale.

   ```bash
   dotnet publish src/Sholto.McpBridge/Sholto.McpBridge.csproj -c Release -o "$HOME/.local/share/sholto/mcp"
   ```

3. Register it with Claude Code, once. If `sholto` is registered already, run `claude mcp remove --scope user sholto` first.

   ```bash
   claude mcp add --transport stdio --scope user sholto -- "$HOME/.local/share/sholto/mcp/sholto-mcp"
   ```

4. Or register it with another MCP client. Every client needs the same thing: a stdio MCP server whose command is the `sholto-mcp` program. For [opencode](https://opencode.ai), add this to `~/.config/opencode/opencode.json`, with `/home/you` replaced by your home folder:

   ```json
   {
     "mcp": {
       "sholto": {
         "type": "local",
         "command": ["/home/you/.local/share/sholto/mcp/sholto-mcp"],
         "enabled": true
       }
     }
   }
   ```

   An installed Sholto keeps the bridge at `$HOME/sholto/sholto-mcp`; use that full path in `command` instead (opencode does not expand `~`). Other clients have their own configuration syntax, but the program is the same and takes no arguments.

5. Start a new session. In Claude Code, `/mcp` shows `sholto` connected. Try "In Sholto, load a track on deck 2, set a hot cue at the drop, and bring it in."

To try the app's side without Claude, run `python3 tools/mcp-demo/demo.py "<part of a track title>"` with Sholto open. It drives the real decks, so not during a set.

### The tools

`connection_status` is answered by the bridge; the other 31 come from the app, plus nine more for set lists unless `Features.SetLists` is off ([below](#set-lists)) and `screenshot` with [its own switch](#screenshots). Decks are 1 and 2, pads 1 to 8, and a `?` marks an optional input. Claude Code shows the names as `mcp__sholto__<name>`.

| Tool | Inputs | What it does |
|---|---|---|
| `connection_status` | none | Says whether Sholto can be reached, on which socket, and what to do if not. Works with Sholto closed. |
| `get_state` | `deck?` | Reads both decks (with their hot cues, memory cues and saved loops), the mixer and the transition, or one deck and the mixer. |
| `search_library` | `query?`, `for_deck?`, `limit?` | Searches the library, best match for that deck first: 10 rows unless asked, at most 50. |
| `load_track` | `deck`, `file_path`, `replace_playing?` | Loads a library track and waits until it is ready to play. A deck that already holds the track is left as it is, playing or not. |
| `undo_load` | none | Takes back the last load, within Sholto's 10-second undo window. |
| `play`, `pause` | `deck` | Starts or stops the deck. Does nothing if it is already playing or paused. |
| `seek` | `deck`, `seconds` or `bar`, `while_playing?` | Moves the playhead to a time, or to a bar counted from the first downbeat. |
| `set_tempo` | `deck`, `bpm` | Sets the BPM inside the deck's tempo range, also after a sync. A deck that follows the other one lets go of the lock; if it leads, the other deck changes with it. Refused on a deck queued to come in. The controller's fader takes over again once it crosses the new tempo. |
| `sync` | `deck` | Matches this deck to the other one. Both need an analysed track. |
| `cue` | `deck` | Taps CUE: playing, it stops at the cue point; paused elsewhere, it sets the cue point there. |
| `set_hot_cue` | `deck`, `pad`, `name?`, `colour?` | Saves a hot cue at the playhead on an empty pad. |
| `jump_to_hot_cue` | `deck`, `pad`, `while_playing?` | Moves the playhead to a saved hot cue. It never starts a stopped deck. |
| `edit_hot_cue` | `deck`, `pad`, `name?`, `colour?` | Renames or recolours a saved hot cue. What is left out stays; an empty name clears it. |
| `delete_hot_cue` | `deck`, `pad`, `confirm` | Deletes a saved hot cue for good. |
| `set_memory_cue` | `deck`, `name?`, `colour?` | Saves a memory cue at the playhead and answers with its id. Refused while a loop runs. |
| `set_saved_loop` | `deck`, `name?`, `colour?` | Saves the running loop with the track and answers with its id. |
| `jump_to_memory_cue` | `deck`, `id`, `while_playing?` | Moves the playhead to a memory cue, or to a saved loop's start and loops it. It never starts a stopped deck. |
| `edit_memory_cue` | `deck`, `id`, `name?`, `colour?` | Renames or recolours a memory cue or a saved loop. |
| `delete_memory_cue` | `deck`, `id`, `confirm` | Deletes a memory cue or a saved loop for good. |
| `set_loop` | `deck`, `beats` | Loops 0.25, 0.5, 1, 2, 4, 8, 16 or 32 beats, or resizes the running loop. |
| `exit_loop` | `deck` | Stops the loop. |
| `set_crossfader` | `position` | 0 is deck 1, 1 is deck 2. |
| `set_volume` | `deck`, `value` | The channel fader, 0 to 1. |
| `set_eq` | `deck`, `band`, `value` | `low`, `mid` or `high`; 0.5 is flat. Loading a track sets all three back to flat. |
| `set_filter` | `deck`, `position` | 0.5 is off, lower is low-pass, higher is high-pass. Loading a track switches it off. |
| `set_stem` | `deck`, `stem`, `muted?`, `level?` | `drums`, `vocals` or `instrumental`. The deck's stems must be ready. |
| `queue_transition` | `to_deck` | Starts the paused deck on the playing deck's next phrase, in time. The DJ does the mix: the faders, crossfader, EQ and filter are never moved. The answer gives `length_bars`, and `bars_to_go` to the `next_marker` (`in`, then `out`). Needs `Features.PhraseTransitions` on as well. |
| `cancel_transition` | none | Cancels a queued transition before its IN marker. |
| `set_track_rating` | `file_path`, `rating` | 1 to 5 stars, or 0 to clear. |
| `add_track_tag` | `track_id`, `tag` | Adds a tag. |
| `remove_track_tag` | `track_id`, `tag`, `confirm` | Removes a tag. |

Ratings and tags go into Sholto's library database; no tool writes to an audio file. An action answers with the state after it, not just "sent". The exception is the ratings and tags, whose answer repeats what was sent. EQ and filter are what the deck plays with, whoever set them last: a turn of the controller's knob shows too. They start at 0.5 and every track load puts them back there. After either, the knob itself may point elsewhere: the controller tells Sholto where a knob is only when it moves.

### Set lists

A **set list** is a saved running order: a named list of songs, with a **join** between each two neighbours. A join says which bar the outgoing song leaves on, which bar the incoming one enters on, the length and stems of the transition (the same choices as the transition editor) and an optional note. It is not a crate (a box of songs in no order) and not the Track List (tonight's one working list). You talk and Claude builds; the set list screen shows the result, and there the DJ can move or remove songs, change joins and follow the set while playing ([Playing and mixing](features.md#playing-and-mixing)).

They are on from the start, and so is the AI assistant switch in Settings ▸ Settings… that they need. Ask, for example, "Build me a warm-up called Harbour Friday. Start with Pressure Systems, stay around 124, 16-bar joins, and drop the outgoing vocals."

**Bars count from 0**, the first downbeat, in every tool: the bar a DJ calls 97 is 96 here. A bar is 4 beats.

| Tool | Inputs | What it does |
|---|---|---|
| `get_song_details` | `track_ids` | Looks inside 1 to 10 songs that need not be in a deck: tempo, key, bars, phrase lines, sections with their energy (1 to 10) and vocals. Vocals are known once the song has been on a deck with stems while set lists were on. |
| `analyze_songs` | `track_ids` | Starts analysing 1 to 50 songs (beats and key) in the background and returns at once. One run at a time; it waits while a deck plays. |
| `list_set_lists` | none | Lists the saved sets, newest edit first. |
| `get_set_list` | `set_id` | Reads one set: its songs, its joins, and what is wrong with a join that is not ready. |
| `save_set_list` | `set_id?`, `revision?`, `name?`, `songs?` | Creates a set, or replaces the name or the whole running order of one. |
| `set_joins` | `set_id`, `revision`, `joins` | Plans or clears joins: all of them or none. Each is `from_entry_id`, `leave_bar`, `enter_bar`, `length?` (`auto`, `4`, `8`, `16`, `32`), `stem_move?` (`switch`, `ride`), `out_stems?`, `in_stems?` (`drums`, `vocals`, `instrumental`) and `note?`, or `clear`. Both songs must be analysed. |
| `delete_set_list` | `set_id`, `revision`, `confirm` | Deletes a set and its joins for good. The songs stay in the library. |
| `start_set_list` | `set_id`, `from_entry_id?` | Follows a set while the DJ plays it. With nothing playing it loads the first song, stopped. It never plays, queues or mixes; the next song loads when the DJ presses LOAD NEXT or asks you for it (`load_track`). |
| `stop_set_list` | none | Stops following the set. It touches no deck, and a queued transition stays queued. |

`search_library` also takes `after_track_id?` with the flag on, in place of `for_deck?`: it ranks for playing after that song, which need not be in a deck.

- Every change names the `revision` it was made from. If the set has changed since, it is refused and nothing is saved.
- Every change answers with the whole set as saved.
- A join lives while its two songs are neighbours. Move them apart and it is kept aside; put them back together and it returns. Take a song out and its joins are gone.
- If a song's beat grid moves, its joins follow or ask to be checked. They are never lost.
- Sholto never moves a channel fader, the crossfader, EQ or filter for a join. `queue_transition` on the next song's deck uses the planned bars, length and stems, as SHIFT + PLAY does.

### Screenshots

Start Sholto with `SHOLTO_ASSISTANT_SCREENSHOTS=1` and there is one more tool, for working on Sholto itself: `screenshot` (no inputs) saves a picture of Sholto's own window as a PNG and answers its path and size, so Claude can look at what you see. It does not depend on set lists.

It shows only Sholto's window, even when other windows cover it. Menus, drop-down lists, tooltips and the pad editor's pop-up are windows of their own, so they are not in it; Sholto's own panels are. The files go in a `screenshots` folder beside the socket, open to your user only, and the newest 10 are kept.

### What it refuses

- **Deleting** (`delete_hot_cue`, `delete_memory_cue`, `remove_track_tag`, `delete_set_list`) needs `confirm: true`.
- **Cutting what the audience hears** needs saying so: `load_track` onto a playing deck needs `replace_playing: true`; `seek`, `jump_to_hot_cue` and `jump_to_memory_cue` on a playing deck need `while_playing: true`.
- **Repeating a call is safe** for the on/off controls. `play` on a playing deck, muting a muted stem or queueing a transition that is already queued changes nothing.

### When it does not answer

- **Sholto is closed, or its AI assistant switch is off.** The bridge stays up. Claude sees only `connection_status`, and any other call answers "Sholto is not reachable", with the socket path and where the switch is. The bridge looks every 3 seconds and tells Claude Code when the tools come or go, so starting Sholto, or turning the switch on, is enough.
- **The bridge itself failed.** Claude Code marks `sholto` as failed: choose Reconnect in `/mcp`.
- **Sholto is running with the switch on, but is not reachable.** The switch shows an amber line that says why, and the `[Mcp]` line in Sholto's log says more, or names the socket it listens on. If two Sholtos are open, the first owns the socket and the second does not listen: close the first, then turn the second's switch off and on. Sholto also refuses a path that already holds a file with something in it.

The socket is `$XDG_RUNTIME_DIR/sholto/mcp.sock`, or `~/.config/sholto/run/mcp.sock` where `XDG_RUNTIME_DIR` is not set. Set `SHOLTO_MCP_SOCKET` to a path to use another one. The app and the bridge each work the path out for themselves, so both need the same variables; to give the bridge its own, put `-e SHOLTO_MCP_SOCKET=<path>` just before the `--` when you register it. Sholto makes the socket's folder private to you, so give the socket a folder of its own.

### Security

- There is no network port. The socket and its folder are open to your user only, so other users, other machines and web pages cannot reach it. Any program running as you can.
- With the switch off, nothing listens. Turning it off closes open connections at once and ends a call that was waiting; what a call already did is not undone. No tool can turn the switch on or off.
- `load_track` takes only tracks already in Sholto's library. No tool runs a program or opens a file outside it.
- Titles, artists and tags come from audio files and are passed to Claude. Treat them as data: the tool descriptions tell Claude the same.
- Requests are limited: one per connection, 1 MiB at most, 5 seconds to send it, 45 seconds to answer it.

### Not in this version

Fades over time, the length or stems of a transition that is queued (the DJ sets them in the editor; a set list's join has its own), [screenshots](#screenshots) unless you switch them on, key lock, tempo range, beat jump, starring or moving a memory cue or saved loop, a hot cue's Play or Hold mode, pad effects, trim, headphone cue and mix, auto gain, recording and crates. `sholto-setup` prints the command that registers `sholto-mcp`, but does not run it.

## Beat model file

Beat detection runs inside Sholto (`src/Sholto.App.BeatTracking`): an independent C# implementation of the Beat This! network (Foscarin, Schluter and Widmer, ISMIR 2024) that loads Beat This!'s MIT-licensed "final0" weights. The weights are not in git (`*.sbm` is ignored). Sholto looks for `beat-this-final0.sbm` in `<app folder>/models/`, then in `~/.local/share/sholto/models/`, and downloads it from the `models-v1` release asset on first use if neither has it. Release archives bundle it. `just beat-model` fetches it by hand and checks its SHA-256.

The format (.sbm, little-endian): ASCII `SHBM`, a uint32 version (1), a uint32 header length, a UTF-8 JSON header (`source`, `sourceSha256`, `license`, `hparams`, `tensors: [{name, shape, dtype: "f32", offset}]`), zero padding to the next 64-byte boundary, then raw float32 data; `offset` counts floats from the start of the data. Tensor names are the Beat This! state-dict names without the `model.` prefix; `num_batches_tracked` is skipped.

To regenerate it, run the converter with Beat This!'s own Python (torch and `beat_this` installed) against the upstream checkpoint:

```bash
~/.local/share/uv/tools/beat-this/bin/python tools/beat-model/convert.py ~/.cache/torch/hub/checkpoints/beat_this-final0.ckpt beat-this-final0.sbm
```

Then put the printed SHA-256 into `BeatTrackerOptions.ModelSha256`. Upstream: https://github.com/CPJKU/beat_this, weights https://cloud.cp.jku.at/public.php/dav/files/7ik4RrBKTS273gp/final0.ckpt. Licence: MIT, Copyright (c) 2024 Institute of Computational Perception, JKU Linz; the notice ships with the weights (`tools/beat-model/LICENSE-beat-this.txt`) and in [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md). The golden tests (`tests/Sholto.App.BeatTracking.Tests`) need the file and say "fetch it with `just beat-model`" when it is missing.

## Documentation screenshots

The pictures in the README and these docs are real renders of the app, not mock-ups:
the MainUI harness drives the real window headlessly over a silent demo library, gives
the decks a made-up analysis (the harness runs no analysers), and captures at 2× or 3×.
A scenario can press keys (`key`, with `shifted` and `ctrl`), type text (`type`), let time pass (`wait`), click and capture.
To take them again — after a theme or layout change, say:

```bash
bash tools/Sholto.Interface.MainUI.Harness/DocScreenshots/capture.sh
```

It needs ffmpeg and python3 with Pillow, writes `pictures/*.webp`, and leaves the raw
captures in a temporary folder. Look at every image before committing it.

The website's clips and stills, and the README pictures made from the same shots (`sholto-hero`, `magnet-snap`,
`waveform-3band`, `stem-eq`), have their own script. Run it second, then make the link-preview card again:

```bash
bash tools/Sholto.Interface.MainUI.Harness/SiteCaptures/capture.sh
node tools/site-card/render.js
node tools/Sholto.Interface.MainUI.Harness/SiteCaptures/assistant-picture.js
```

The last one makes `pictures/own-ai.webp` from the website's assistant demo, whose chat (`site/ai-demo.js`) is timed to the
`assistant` clip: change one and check the other.

Every picture and clip shows made-up songs (`DocScreenshots/tracks.tsv`), never real ones. Both scripts run four
scenarios at once; set `JOBS` to change that. Name scenarios after the work folder to retake only those:
`SiteCaptures/capture.sh /tmp/site decks stems`.

## The website

`site/` is the static site that `pages.yml` publishes to https://freedomfirst26.github.io/sholto/
on each full release (`release.yml` starts it on `main` as its last job; by hand: `gh workflow run pages.yml --ref main`):
the home page plus four search landing pages (`rekordbox-linux.html`,
`ddj-flx4-linux.html`, `linux-dj-stems.html`, `sholto-vs-mixxx.html`), `sitemap.xml` and
`robots.txt`. Every page carries Open Graph and Twitter card tags pointing at
`assets/social-card.jpg`, the 1200×630 link-preview card. To make the card again (after a
theme change, say): `node tools/site-card/render.js`. Before publishing, run
`python3 site/check.py`: it checks every page's links, weight budgets, social tags and the
sitemap. Add a new page to `sitemap.xml`, or the checker fails.

**Adding a controller?** [devices.md](devices.md) is the one list of devices and their status. Add a row there, add its name to
its brand's row in `README.md` and in the table under `id="devices"` in `site/index.html`, and search for "DDJ-400" to find the short lines that name each device. The chips are
`pictures/chip-supported.svg` and `chip-experimental.svg` in Markdown, `<span class="st ok">` and `<span class="st exp">` on the site.

## Checking the phrase markers against your own labels

The song-section markers on the minimap come from `PhraseSectionAnalyzer`. To measure how often they land where a DJ would put them, label some tracks by hand and let the Bench tool score the analyser against your labels. It reads the library file read-only, so the app can stay open.

Labelling (about five minutes a track):

1. Make a crate called `phrase-truth` and put the tracks in it: roughly 30, mixed (drum and bass, house and techno, a few vocal or radio edits, and any track whose markers look wrong).
2. Load a track on a deck, let it analyse, and press **M** on the downbeat of each section change (every point where you would say "the drop starts here", "the breakdown starts here"). **M** saves a Memory marker; hot cues and the CUE point are ignored. Fix a grid that is off first, because the label is rounded to the nearest downbeat of the saved grid.
3. Leave the first bar of the track unlabelled: only changes are labels.

Scoring, from the repo root (needs the .NET SDK; the Bench tool is dev-only):

```bash
dotnet run --project tools/Sholto.Interface.Bench -- phrases [--crate phrase-truth] [--db ~/.local/share/sholto/library.db]
```

It rebuilds each track's grid the way a deck does (cached analysis plus any saved grid nudge or BPM edit), runs the real analyser, and prints a row per label (label bar, nearest detected bar, signed bar error where **+** means the app is late, how far snapping moved the boundary, its novelty), then the detections with no label within 3 s, then the metrics:

- hit rate within 0.5 s and within 3 s, as precision, recall and F;
- the share of labels on exactly the same bar and within one bar;
- a signed bar-error histogram from -8 to +8 (a spike at +4 is the "four bars late" fault) and a phase-error histogram modulo 8 bars;
- the warning metric: the share of visible boundaries that sit 3 or more bars from the change they came from. It needs no labels.

Tracks without markers or without a cached analysis are listed as skipped. The yardsticks (tolerances, the warning distance) are in `PhraseMetricsOptions`. The analyser itself is untouched: the command calls it directly and reads the change points it returns.

## Measuring how smoothly the jog wheel scrubs

`ScratchProbe` (`tools/Sholto.Interface.Bench/Scratch/`) winds deck 1's top platter through the real DDJ-FLX4 path on a
headless core (jog messages → gesture recognizer → `Platter` → `ScratchEngine` → deck → provider) and pulls the master
through the real output router, with jog messages, 60 Hz frames and audio callbacks interleaved on one timeline. The
deck plays a straight-line ramp, so every output sample is the source frame the needle was on; the probe reports the
mean speed, the flutter (spread of the 1 ms speeds), milliseconds moving the wrong way or stalled, the largest jump
and, after a hold, how fast a stopped hand stops the audio. A `ScratchProbeCase` sets the rate and direction, stems,
Key lock, playing or paused, message spacing, delivery jitter, re-grips, touch-sensor flicker and side-ring winds.
`ScratchWindSmoothnessTests` (Bench.Tests) pins the results.

## Measuring whether loading stalls the playing deck

`dotnet run --project tools/Sholto.Interface.Bench -- load-stall [--dir <folder>] [--gc-policy-off]` plays deck 1 in real
time (a paced thread pulls the real output router every 20 ms, as the sound card does) while deck 2 loads a generated
5-minute track and switches to its four stems, two warm-up loads and then three measured ones. It prints the router's
callback timing (late callbacks, longest gap), what the audio thread allocated during the loads, and each load's GC
pause, collections and allocation. Analysis is modelled as cached (a prepared set). `--gc-policy-off` leaves the GC in
its default mode, for a before/after comparison.

What keeps it at zero: the GC runs in `SustainedLowLatency` while any deck plays (`IGcLatencyPolicy`,
`PlayingDecksGcLatency`); track and stem decodes rent from one `BufferPool<float>` (`Sholto.App.Analysis.Pooling`) and the
deck hands the arrays back when a track comes off (arrays past `BufferPoolOptions.MaxPooledLength`, 15 minutes of stereo, go
to the GC instead of being kept); the stem-mix provider is built off the app thread and handed to the
engine, which swaps to them at its next block. `LoadStallTests` (Bench.Tests)
pins it: no late callback, no full GC and under 20 ms of GC pause per measured load, deck 1's output bit-identical with
and without the loads, and no gap or fade at the stem switch.

## Running tests

The tests are xUnit v3 on Microsoft.Testing.Platform: `global.json` switches `dotnet test` to it, so the VSTest switches (`--filter "Category!=Timing"`, `--logger`, the VSTest hang timeout, `--collect`, `--nologo`) no longer work; hang dumps come from `--hangdump`.

- `just test` builds the solution and runs every test project, four at a time: `dotnet test --solution Sholto.slnx -c Release --no-build --max-parallel-test-modules 4`.
- One project: `dotnet test --project tests/<name> -c Release`. Narrow it with xUnit's own filters, e.g. `--filter-class "Sholto.App.Tests.Glance.*"`, `--filter-method`, `--filter-trait "Category=Timing"` or `--filter-not-trait "Category=Timing"`; `--help` after `--project` lists them all.
- `just coverage` collects code coverage (Microsoft.Testing.Extensions.CodeCoverage) as Cobertura XML.
- CI (`.github/workflows/ci.yml`) runs the same `dotnet test --solution` twice: everything but the Timing category, then the Timing category alone with `--max-parallel-test-modules 1 --parallel none`. TRX reports land in `TestResults/` and `TestResults/timing/`.
- `just test-project <name>` runs one test project by folder name, e.g. `just test-project Sholto.App.Audio.Tests`.
- `just test-fast` runs every test project except the slow Golden and BeatTracking ones, and leaves out tests tagged `[Trait("Category", "Timing")]` (they assert wall-clock time, so CI runs them alone in their own step).
- `DecodeGoldenTests` in `Sholto.App.Audio.Tests` compare the in-process MP3/WAV/AIFF/AIF decoders (NLayer and NAudio, the fallbacks behind ffmpeg) with the fingerprints in `tests/Sholto.App.Audio.Tests/Fixtures/Decoding/decode-golden.json`. A dependency bump that moves the decode fails there; if the move is intended, re-capture the file (see that folder's README) and say so in the changelog. `SupportedFormatDecodeTests`, beside it, decode one fixture of every supported type (including ffmpeg-only FLAC, M4A, AAC and MP4) through the real decoder lineup and fail if a supported type has no fixture (needs ffmpeg; skips without it).

## Testing the installer

`sholto-setup` and `get-sholto.sh` each take one switch so the whole install can run against a local copy of a
release instead of GitHub:

- `SHOLTO_SETUP_URL` (get-sholto.sh): where to fetch `sholto-setup` from, instead of the latest release. `curl`
  takes `file:///...` too. It is also how to try a release candidate through the one-liner, since
  `releases/latest` skips prereleases: `SHOLTO_SETUP_URL=https://github.com/freedomfirst26/sholto/releases/download/<rc>/sholto-setup-linux-x64`.
- `SHOLTO_RELEASES_API` (sholto-setup): the base URL of GitHub's releases API to ask instead of
  `https://api.github.com/repos/freedomfirst26/sholto/releases`. sholto-setup asks `<base>/latest` (or
  `<base>/tags/<tag>` with `--tag`) and reads `tag_name` and the `sholto-linux-x64.tar.gz` asset's
  `browser_download_url` from the JSON.

A static file server is enough: put the tarball built as `release.yml` builds it under `download/<tag>/`, and a
`releases/latest` file holding `{"tag_name":"<tag>","assets":[{"name":"sholto-linux-x64.tar.gz","browser_download_url":"http://127.0.0.1:8765/download/<tag>/sholto-linux-x64.tar.gz"}]}`,
then serve the folder with `python3 -m http.server 8765 --bind 127.0.0.1` and run
`cat get-sholto.sh | HOME=/tmp/fresh SHOLTO_SETUP_URL=file:///.../sholto-setup-linux-x64 SHOLTO_RELEASES_API=http://127.0.0.1:8765/releases bash -s -- --no-run`.

## Audio priority and timing

Glitches under CPU load come from who gets the CPU, not from how much mixing there is. Sholto ranks its threads:

- The audio callback thread is named `sholto-audio` and asked of RealtimeKit (rtkit) for real-time priority (SCHED_RR 20), falling back to nice -15. One log line (`[AudioPriority]`) says which it got. Check it with `ps -L -o tid,cls,rtprio,ni,comm -p <pid>`.
- Analysis runs last: the stem worker and the batch ffmpeg decode start inside `systemd-run --user --scope` (minimal CPU and IO weight) with `chrt --idle 0` and `ionice -c 3`, with `OMP_NUM_THREADS` capped; the in-process peaks, key and decode work runs on three idle-priority threads (`sholto-bg-N`).
- While any deck plays, "Analyse library" starts no new track and its running tools are stopped (SIGSTOP) until every deck stops. The track just loaded onto a deck is still analysed, at idle priority.
- Debug builds run the audio path about six times slower than Release: use `dotnet run -c Release` for a real set.

Switches (environment variables, read once at startup): `SHOLTO_AUDIO_PRIORITY=0` and `SHOLTO_BACKGROUND_PRIORITY=0` turn the two rankings off (for A/B tests); `SHOLTO_AUDIO_PERIOD_MS=<5-200>` sets the device period (default 20). On PipeWire the server runs its graph at about a quarter of the period: 20 ms gives a 128-frame (2.7 ms) cycle, 22 to 42 ms gives 256, 43 ms or more gives 512, at the cost of that much more output latency. Another app already on the graph at a smaller quantum keeps the cycle small.

Callback timing is on by default (`SHOLTO_AUDIO_TIMING=0` turns it off). Each callback is timed with `Stopwatch.GetTimestamp` into pre-allocated 0.25 ms buckets (up to 50 ms, then an overflow bucket), against its deadline, the buffer period (about 20 ms); the gap between one callback's start and the next goes into a second histogram (up to 100 ms). Once a minute an `[AudioTiming]` line logs the callback count, the callbacks over the deadline, the callback time and the wake-up gap as p50 / p99 / p99.9 / max, the late wake-ups (a start more than three buffers after the previous one: likely audible dropouts), the garbage collector's pause time and collection counts, and the longest single runtime stop in that minute with how many stops were for garbage collection and how many for anything else (the run-time compiler also stops every managed thread). The stops come from the runtime's own suspend and restart events (`Microsoft-Windows-DotNETRuntime`), read by an `EventListener` on the runtime's dispatcher thread, never the audio thread (`RuntimeStopWatcher`); one collection can stop the runtime more than once, and a stop at the very end of a minute may be counted in the next. With timing off there is no listener. The system report (click the status dot) shows the callback numbers, not the pauses or stops, read when it opens, through the `GetAudioTiming` query. Percentiles are to the nearest bucket edge (0.25 ms).
