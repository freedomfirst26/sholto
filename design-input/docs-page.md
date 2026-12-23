<!-- Draft for docs/bring-your-own-ai.md. Written for the day it launches: see "Blockers" in notes.md.
     Lines marked (check) depend on work that is not built yet. -->

# Bring your own AI

You pick the songs. Then tell an AI assistant how the set should run, in your own words: "Open slow. Night Ferry is my peak, put it fourth." It puts your set list in that order and plans how each song meets the next. You change what you don't like, and you play it.

You bring the assistant. Sholto has none inside, and nothing connects until you connect one.

It is made with **MCP**, an open standard that lets an AI assistant use other programs.

## What to ask for

Copy any of these and change the names. You don't need special wording.

### 1. Put your songs in a set

> Put my #friday songs in a set called Harbour Friday.

Tag the songs you want in Sholto first (here, `#friday`), or name them one by one in the chat. They appear in Sholto as a set list, each with its key, tempo and waveform. Nothing is added that you didn't ask for.

### 2. Say how it should run

> Open slow. Night Ferry is my peak, put it fourth. Keep the two vocals apart.

Your assistant puts your songs in that order and plans the **joins**. A join is where two songs meet: the bar one leaves on, the bar the next comes in on, how long they overlap, and whether it is a blend (a gradual fade) or a cut (a switch on the bar).

Say which song is the peak. Sholto knows a song's tempo, key and sections, but not how it feels in a room. You do.

![A set list: songs with their waveforms, and the third join opened to show both songs, the overlap and the fade](../pictures/set-list-join.webp)

### 3. Change your mind

Drag a song to move it. Click a join to move it, resize it, or switch it between a blend and a cut. Or say it:

> I moved Low Tide to open. Redo the joins around it.

> Make the last join an 8-bar cut.

When you move a song, the joins it had are put aside, and the new gaps show a dashed ring until they are planned. Put the song back and its old joins return.

### 4. Ask what would fit

> What would fit between Night Ferry and Paper Satellites?

You get a few songs from your own library whose key and tempo suit the gap. Pick one and say so, and it goes in. If you like none of them, nothing changes.

It works for a song that is playing, too: *"What goes with this one?"*

### 5. Play your set

Press START at the top right of the set list, then PLAY on the deck. Sholto loads each next song and starts it on the bar you planned, in time and at the right tempo, and counts the bars down for you. **You do the fades**, and you can take over at any moment.

![The same set playing: two songs done, the third on deck 1, the fourth waiting on deck 2, and 6 bars to go](../pictures/set-list-playing.webp)

### 6. Get your songs ready

> Put a hot cue on each drop in my #friday songs, and name them.

It loads each song on a deck and sets named hot cues at the drops Sholto found. It can add your tags and star ratings too. Do this at home, not during a set: it needs a free deck, and hot cues only go on empty pads. Check them by ear, because Sholto can be wrong about where a drop starts.

### 7. Practise a mix

> Load Low Tide and Glass Harbour and start the first one. I'll bring the second in on the phrase. Tell me how I did.

Dance music moves in blocks of 8, 16 or 32 bars, called phrases. Your assistant sets the two songs up and hands over to you. Afterwards it reads where the decks are and tells you whether you came in on the phrase, or how many beats early or late. For anything finer, watch the [phase meter](deck.md#phase-meter) between the decks.

### 8. For developers and testers

> Load these two songs, sync them, set a 4-beat loop on deck 2, and tell me if the decks are still in time. Do it ten times.

Handy for repeating a bug or checking a build. All the tools are listed in [For developers](developers.md#driving-sholto-from-claude-code-mcp).

## Connecting your assistant

Your assistant has to speak MCP and run on the same computer as Sholto. The steps below are for [Claude Code](https://claude.com/claude-code). Other assistants have their own way to add an MCP program; we haven't tried them with Sholto yet.

1. **Tell Claude Code about Sholto.** (check) Paste this in a terminal, once. `sholto-mcp` is the small program that passes messages between the two, and it comes with Sholto.

   ```bash
   claude mcp add --transport stdio --scope user sholto -- "$HOME/sholto/sholto-mcp"
   ```

2. **Try it.** With Sholto open, start a new Claude Code session and ask: *"What's on my decks in Sholto?"*

**It says it can't reach Sholto?** Check that Sholto is open, that only one is running, and that the switch in **Settings ▸ AI assistant** is on. (check) More: [When it does not answer](developers.md#when-it-does-not-answer).

**To switch it off,** turn off **Settings ▸ AI assistant**. (check) No assistant can connect until you turn it on again.

## What stays with you

- **The sound.** Your assistant can't hear. It works from tempo, key, sections, tags and where each deck is.
- **The fades.** It can put a fader or knob in a position, but it can't ride one smoothly.
- **Your controller.** It works the Sholto app. Nothing on your DDJ-FLX4 moves, so a fader it has set on screen may not match the one under your hand.
- **The moment.** Each request takes a few seconds or more. Ask for what comes next, not for something that has to land on a beat.
- **Recording, crates, pad effects, headphone cue, key lock and trim.** It can't use those.

Two things to know when you plan a set:

- **Songs need analysing first.** Until Sholto has worked out a song's beats and key, no join can be planned for it. You can ask your assistant to start that.
- **Vocals need a hint.** Sholto knows where a song's vocals are once it has been on a deck with its stems. Before that, tag it `#vocal` or say which songs have them.

It can get things wrong, like any AI assistant, so look over the set before you play it out.

### What protects your music

Sholto refuses to replace a song that is playing, jump around in it, or delete a hot cue, tag or set list, unless your assistant states that this is what it means to do. It refuses a change to a set you have edited since the assistant last read it. It never changes your music files, and it can only load songs already in your library. If the wrong song loads, **Ctrl + Z** puts the last one back within 10 seconds.

## Privacy

- **Nothing connects until you connect it.** Sholto is ready for an assistant from the start, but it doesn't look for one or contact one.
- **Only this computer.** Other computers and web pages can't reach it. Programs you run under your own login can, so if you will never use an assistant, you can switch it off.
- **Sholto sends nothing over the internet for this. Your assistant may.** Most assistants run on their maker's servers, so what yours reads from Sholto goes there: song titles, artists, tags and ratings, what is on your decks, your set lists, and where the files are on your computer, which can include your user name. The music itself is not sent. That company's privacy policy covers the rest.
