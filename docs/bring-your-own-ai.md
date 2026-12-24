# Bring your own AI

Ask the AI assistant you already use, in plain words, and it does it in the Sholto you have open:

> What goes with this one?

> Midnight Circuit. Load it on deck 2 and sync it.

> Put a hot cue on the drop and call it Drop.

![A chat with an assistant beside Sholto's two decks: three songs that fit, the chosen one loaded on deck 2 and synced to 128, and a hot cue named Drop](../pictures/own-ai.webp)

*The three requests, and what they did on the decks. The songs are made up.*

You choose the songs and you play them. It helps when you ask, and a suggestion is only ever an answer to your question.

You bring the assistant. Sholto has none inside, and nothing connects until you connect it. It works the Sholto app, not your controller, and it can't hear the music.

It is made with **MCP**, an open standard that lets an AI assistant use other programs.

<!-- BYO-AI launch: replace this split with one short intro, and move the "Coming soon" section's examples up into "What to ask for" -->
**What works today**

- Find songs in your library that suit the one on a deck.
- Get songs ready: named hot cues, tags and star ratings.
- Load, sync, start and loop the decks, for your next song, to practise a mix or to test Sholto.

It comes with Sholto. [Connecting your assistant](#connecting-your-assistant) takes one command, and a switch in Settings turns it off.

**Coming soon**

- [Talking a set list into shape](#coming-soon-talk-your-set-into-shape): your songs, in the order you describe, with the joins planned.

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

Your assistant has to speak MCP and run on the same computer as Sholto. The steps below are for [Claude Code](https://claude.com/claude-code). Other assistants have their own way to add an MCP program; we haven't tried them with Sholto yet.

1. **Tell Claude Code about Sholto,** once, in a terminal. If you installed Sholto somewhere else, use that folder.

   ```bash
   claude mcp add --transport stdio --scope user sholto -- "$HOME/sholto/sholto-mcp"
   ```

2. **Try it.** With Sholto open, start a new Claude Code session and ask: *"What's on my decks in Sholto?"*

**It says it can't reach Sholto?** Check that Sholto is open, that only one is running, and that **AI assistant** is on in **Settings ▸ Settings…**. If something is wrong, the switch says what. More: [When it does not answer](developers.md#when-it-does-not-answer).

**To switch it off,** turn off **AI assistant** in **Settings ▸ Settings…**. A connected assistant is cut off at once, and nothing listens until you turn it on again. Sholto remembers your choice.

![Settings, with the AI assistant switch under the two Backspin knobs](../pictures/settings-platter-feel.webp)

## What stays with you

- **The sound.** Your assistant can't hear. It works from tempo, key, sections, tags and where each deck is.
- **The fades.** It can put a fader or knob in a position, but it can't ride one smoothly.
- **Your controller.** It works the Sholto app. No fader or knob on your DDJ-FLX4 moves, so one it has set on screen may not match the one under your hand. It does see it when you turn an EQ or filter knob.
- **The moment.** An answer can take several seconds. Ask for what comes next, not for something that has to land on a beat.
- **Recording, crates, pad effects, headphone cue, key lock and trim.** It can't use those.

It can get things wrong, like any AI assistant, so check what it did before you play it out.

### What protects your music

Sholto refuses to replace a song that is playing, jump around in it, or delete a cue, saved loop or tag, unless your assistant states that this is what it means to do. It never changes your music files, and it can only load songs already in your library. If the wrong song loads, **Ctrl + Z** puts the last one back within 10 seconds.

## Privacy

<!-- BYO-AI launch: add set lists to what the assistant reads -->
- **Nothing connects until you connect it.** Sholto listens for an assistant on this computer, but never looks for one or contacts one. With the switch off, nothing listens.
- **Only this computer.** Other computers, other users and web pages can't reach it. While it is on, programs you run under your own login can.
- **Sholto sends nothing over the internet for this. Your assistant may.** Most assistants run on their maker's servers, so what yours reads from Sholto goes there: song titles, artists, genres, tags and ratings, what is on your decks, and where the files are on your computer, which can include your user name. The music itself is not sent. That company's privacy policy covers the rest.

## Coming soon: talk your set into shape

<!-- BYO-AI launch: this whole section moves up into "What to ask for" and loses its "not in Sholto yet" line; the set-list pictures, once retaken, go in here -->
This is switched off in Sholto while we finish it, and it may change before it arrives. To try it early, see [Set lists](developers.md#set-lists).

You pick the songs, then say how the set should run. Your assistant puts them in that order and plans the **joins**. A join is where two songs meet: the bar one leaves on, the bar the next comes in on, how many bars you have for the mix, and which stems drop out or come in.

1. **Put your songs in a set.** *"Put my #friday songs in a set called Harbour Friday."* They appear in Sholto as a set list. Nothing is added that you didn't ask for.
2. **Say how it should run.** *"Open slow. Night Ferry is my peak, put it fourth. Keep the two vocals apart."* You say which song is the peak: Sholto knows a song's tempo, key and sections, but not how it feels in a room. You do.
3. **Change your mind.** Drag a song or click a join to change it by hand, or say it: *"I moved Low Tide to open. Redo the joins around it."*
4. **Ask what would fit.** *"What would fit between Night Ferry and Paper Satellites?"* You get a few songs from your own library. Pick one and it goes in. If you like none of them, nothing changes.
5. **Play it.** Press START, then PLAY. Load each next song with LOAD NEXT and queue it with SHIFT + PLAY: Sholto starts it on the bar you planned. **You do the mix.** Nothing plays or fades by itself.
