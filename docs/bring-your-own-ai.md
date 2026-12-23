# Bring your own AI

You pick the songs and you play them. An AI assistant you already use can help with the work around that, when you ask it to, in your own words. A suggestion is only ever an answer to your question.

You bring the assistant. Sholto has none inside, and nothing can connect until you turn this on.

It is made with **MCP**, an open standard that lets an AI assistant use other programs.

<!-- BYO-AI launch: replace this split with one short intro, and move the "Coming soon" section's examples up into "What to ask for" -->
**What works today**

- Find songs in your library that suit the one on a deck.
- Get songs ready: named hot cues, tags and star ratings.
- Load, start, sync and loop the decks, to practise a mix or test Sholto.

It is an early version: off by default, turned on in a settings file, and part of it has to be [built from source](#connecting-your-assistant).

**Coming soon**

- [Talking a set list into shape](#coming-soon-talk-your-set-into-shape): your songs, in the order you describe, with the joins planned.
- The connecting program included in the download, and a switch in Settings.

## What to ask for today

Copy any of these and change the names. You don't need special wording. Songs need analysing first: until Sholto has worked out a song's beats and key, your assistant has little to go on.

### Find what goes with a song

> What goes with the song on deck 1? Show me five, and don't load anything.

You get songs from your own library, best match first by key and tempo. Pick one, or none. It can search the way you do, too, by name, tempo, key or tag: *"Show me my #friday songs around 124."*

### Get your songs ready

> Put a hot cue on each drop in my #friday songs, and name them.

It loads each song on a deck and sets named hot cues at the drops Sholto found. It can add your tags and star ratings too. Do this at home, not during a set: it needs a free deck, and hot cues only go on empty pads. Check them by ear, because Sholto can be wrong about where a drop starts.

### Practise a mix

> Load Low Tide on deck 1 and Glass Harbour on deck 2, match their tempo and start the first one. I'll bring the second in on the phrase. Tell me how I did.

Dance music moves in blocks of 8, 16 or 32 bars, called phrases. Your assistant sets the two songs up and hands over to you. Afterwards it reads where the decks are, and can work out whether you came in on the phrase or some beats early or late. For anything finer, watch the [phase meter](deck.md#phase-meter) between the decks.

### For developers and testers

> Load these two songs, sync them, set a 4-beat loop on deck 2, and tell me where both decks are. Do it ten times.

Handy for repeating a bug or checking a build. All the tools are listed in [For developers](developers.md#the-tools).

## Connecting your assistant

<!-- BYO-AI launch: replace steps 1 and 2 with the bridge from the download ("$HOME/sholto/sholto-mcp"), and the switch-off text with the Settings switch -->
Your assistant has to speak MCP and run on the same computer as Sholto. The steps below are for [Claude Code](https://claude.com/claude-code). Other assistants have their own way to add an MCP program; we haven't tried them with Sholto yet.

For now this needs a terminal and the .NET 10 SDK, which `install.sh` sets up when you [build from source](install.md#option-3--build-from-source).

1. **Turn it on in Sholto.** Put this in `~/.config/sholto/settings.json` (create the file if it isn't there; if it is, keep what it already holds), then restart Sholto.

   ```json
   { "Features": { "Mcp": true } }
   ```

2. **Build `sholto-mcp`,** the small program that passes messages between the two. It is not in the download yet.

   ```bash
   git clone https://github.com/freedomfirst26/sholto.git
   cd sholto
   dotnet publish src/Sholto.McpBridge/Sholto.McpBridge.csproj -c Release -o "$HOME/.local/share/sholto/mcp"
   ```

3. **Tell Claude Code about it,** once.

   ```bash
   claude mcp add --transport stdio --scope user sholto -- "$HOME/.local/share/sholto/mcp/sholto-mcp"
   ```

4. **Try it.** With Sholto open, start a new Claude Code session and ask: *"What's on my decks in Sholto?"*

**It says it can't reach Sholto?** Check that Sholto is open, that only one is running, and that you restarted it after step 1. More: [When it does not answer](developers.md#when-it-does-not-answer).

**To switch it off,** change `true` to `false` in the settings file and restart Sholto. Nothing listens until you turn it on again.

## What stays with you

- **The sound.** Your assistant can't hear. It works from tempo, key, sections, tags and where each deck is.
- **The fades.** It can put a fader or knob in a position, but it can't ride one smoothly.
- **Your controller.** It works the Sholto app. No fader or knob on your DDJ-FLX4 moves, so one it has set on screen may not match the one under your hand.
- **The moment.** An answer can take several seconds. Ask for what comes next, not for something that has to land on a beat.
- **Recording, crates, memory cues, pad effects, headphone cue, key lock and trim.** It can't use those.

It can get things wrong, like any AI assistant, so check what it did before you play it out.

### What protects your music

Sholto refuses to replace a song that is playing, jump around in it, or delete a hot cue or tag, unless your assistant states that this is what it means to do. It never changes your music files, and it can only load songs already in your library. If the wrong song loads, **Ctrl + Z** puts the last one back within 10 seconds.

## Privacy

<!-- BYO-AI launch: if MCP is on by default, the first point becomes "Nothing connects until you connect it", and add set lists to what the assistant reads -->
- **Off until you turn it on.** Until then nothing listens and no assistant can connect. Sholto never looks for one or contacts one.
- **Only this computer.** Other computers, other users and web pages can't reach it. Once it is on, programs you run under your own login can.
- **Sholto sends nothing over the internet for this. Your assistant may.** Most assistants run on their maker's servers, so what yours reads from Sholto goes there: song titles, artists, genres, tags and ratings, what is on your decks, and where the files are on your computer, which can include your user name. The music itself is not sent. That company's privacy policy covers the rest.

## Coming soon: talk your set into shape

<!-- BYO-AI launch: this whole section moves up into "What to ask for" and loses its "not in Sholto yet" line; the two set-list pictures go in here -->
None of this is in Sholto yet. It is what we are building, and it may change before it arrives.

You pick the songs, then say how the set should run. Your assistant puts them in that order and plans the **joins**. A join is where two songs meet: the bar one leaves on, the bar the next comes in on, how long they overlap, and whether it is a blend (a gradual fade) or a cut (a switch on the bar).

1. **Put your songs in a set.** *"Put my #friday songs in a set called Harbour Friday."* They appear in Sholto as a set list. Nothing is added that you didn't ask for.
2. **Say how it should run.** *"Open slow. Night Ferry is my peak, put it fourth. Keep the two vocals apart."* You say which song is the peak: Sholto knows a song's tempo, key and sections, but not how it feels in a room. You do.
3. **Change your mind.** Drag a song or click a join to change it by hand, or say it: *"I moved Low Tide to open. Redo the joins around it."*
4. **Ask what would fit.** *"What would fit between Night Ferry and Paper Satellites?"* You get a few songs from your own library. Pick one and it goes in. If you like none of them, nothing changes.
5. **Play it.** Press START, then PLAY. Sholto loads each next song and starts it on the bar you planned. **You do the fades**, and you can take over at any moment.

Two more things come with it: `sholto-mcp` in the download, so there is nothing to build, and a switch in Settings to turn the connection off.
