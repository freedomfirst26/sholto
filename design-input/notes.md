# Bring your own AI: notes (round 2)

- `index.html`: the chosen Chat, at desktop and phone width, and the other headline.
- `round1-index.html`: the first three options.
- `option-chat.html?t=20` freezes a second; `?alt` shows the other headline.

## The angle

The DJ chooses the songs. The chat is for the running order and the joins. A suggestion is a question the DJ asks and answers.

| Second | Who | What |
|---|---|---|
| 0 | DJ | Five of their own songs are in the set; the request is typed |
| 3 | Assistant | Reorders them, plans the joins |
| 8 | DJ, by hand | Drags Low Tide to the top; two joins open up |
| 12 | DJ asks | Those two joins are redone; Low Tide stays |
| 17 | DJ asks | "What would fit between…", three choices |
| 22 | DJ picks | Copper Wire goes in |
| 27 | DJ, by hand | Presses START, then both hands on the faders |

- At the end the DJ's own mixer slides over the chat: while you play, the chat has nothing to do.
- First frame: songs plus the full request. Reduced motion: the finished order, with request and answer.

## Copy

| Where | Text |
|---|---|
| Headline | Bring your own AI |
| Other headline | Talk your set into shape |
| Support | Pick your songs and say how the set should run. The AI assistant you already use lays it out and plans the joins. You change what you don't like, and you play it. |
| Button | Connect yours |
| Chips | Made with MCP · Nothing connects until you connect it |
| Captions | Drag a song. Click a join. It's your set. / The fades are yours. |
| Small print | You choose the assistant; there is none inside Sholto. Once connected, it can read your songs, sets and decks, and what it reads goes to the service behind it. You can switch it off in Settings. |

**Headline pick: "Talk your set into shape"**, with "Bring your own AI" as the small line above it. It leads with what the DJ does, which answers the worry about AI taking over. "Bring your own AI" leads with the AI.

**No product names in marketing (maintainer's decision, 2026-12-23).** "Tested with Claude Code" is gone from the page and the README row, and no other name replaces it. The docs name Claude Code only in the setup steps, where the command needs it. This replaces the round 1 wording. The two `docs/features.md` bullets on the branch still say "Claude": reword them to "your assistant" when they are shortened.

Still true from round 1: never "controls your DJ controller", "AI-powered", "works with any AI" or "mixes for you".

## Checked against `origin/feat/set-lists`

| Story step | Works today | By |
|---|---|---|
| Set from tagged songs | Yes | `search_library` with `#friday`, `save_set_list` |
| Reorder | Yes | `save_set_list` |
| Plan joins | Yes | `set_joins`, both songs analysed |
| Drag by hand | Yes | Set list screen |
| Moved song leaves unplanned joins | Yes | Old joins kept aside |
| Suggest for a gap | Partly | See gap 3 |
| Add the pick | Yes | `save_set_list` |
| START and follow | Yes | Set list screen; needs `PhraseTransitions` |

## Blockers before launch

1. **Set lists released, and on by default.** `SetLists` is an off-by-default flag.
2. **`PhraseTransitions` on by default.** With it off there is no START button, so the ending can't happen.
3. **MCP on by default, with a Settings switch.** Not built. The small print, one chip and the docs depend on it. The docs draft calls it "Settings ▸ AI assistant". Switching off must close the socket at once, not after a restart, or the docs must say so.
4. **`sholto-mcp` in the release download.** The docs assume `~/sholto/sholto-mcp`.
5. **Real recordings** in place of the drawn screens.
6. **One clean-machine run** of this exact story.

## Gaps the story works around

None stops this page. Each would make "you pick the songs" stronger.

1. **You can't start a set or add a song by hand.** The set list screen can move, remove, join and play; new sets and added songs come only through the assistant. This is the one to fix first: a DJ who wants no AI can't make a set at all.
2. **The assistant can't read the Track List or crates.** So the story uses a tag. "Use my Track List" would be more natural.
3. **"Between these two" is ranked after the first song only.** The assistant has to check the second itself, from key and tempo.
4. **Energy is measured inside each song, not between songs.** The assistant can't tell which song is the peak, so the DJ says it. That suits the angle.
5. **Vocals are known only after a song has been on a deck with stems,** or if it is tagged.
6. **Nothing pins a song.** A dragged song stays because the assistant re-reads the set and is asked to leave it; Sholto only refuses changes made from an out-of-date copy. So the page never promises it is locked.

## Where links go

| Place | Change |
|---|---|
| Landing page | New section after Record, before Controller; id `ai` |
| "Connect yours" | docs/bring-your-own-ai.md, main branch |
| Landing top bar | Jump chip and search entry |
| Landing FAQ | "Does Sholto have AI in it?" |
| docs/README.md | Add to "Other pages" |
| docs/features.md | Shorten the two bullets; link here |
| docs/developers.md | Keep the tools; link up; update "off by default" |
| README features table | New row, below |

README row:

`| **Bring your own AI** | Pick your songs and tell the AI assistant you already use how the set should run. It lays out the order and plans the joins; you change what you like and play it. Made with MCP. |`

FAQ answer: "No. You can connect an assistant you already use to help lay out your set lists. Nothing connects until you do. What it reads (song titles, tags, file locations, your sets and decks) goes to the service behind it."

## Build notes

- START loads the first two songs; the DJ then presses PLAY. The mockup runs straight on. Playback is speeded up; the real recording should cut instead.
- All songs and artists are made up.
- The assistant's screenshot tool is also unreleased and is not mentioned.
