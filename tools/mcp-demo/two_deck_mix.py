#!/usr/bin/env python3
"""Plays the same two-song mix on a running Sholto every time, over its MCP socket and without Claude, so that two sound
engines can be compared by ear: tempo, EQ, filter, loop, stems and a crossfade.
Usage: python3 tools/mcp-demo/two_deck_mix.py "<first song>" "<second song>"

It takes about two minutes. Exit code: 0 done, 1 a step failed, 2 not started (wrong usage, or a deck is playing)."""
import sys
import time

from demo import StepFailed, call, deck_with_bars

STEP_SECONDS = 8            # about four bars
FADE_STEPS = 16
STEMS_WAIT_SECONDS = 300    # splitting a song without a graphics card takes minutes
BANDS = ("low", "mid", "high")


def find(text, deck):
    tracks = call("search_library", query=text, for_deck=deck, limit=1)["tracks"]
    if not tracks:
        raise StepFailed(f"nothing in the library matches '{text}'")
    return tracks[0]


def step(words, *calls):
    print(f"  {words}", flush=True)
    for tool, arguments in calls:
        call(tool, **arguments)
    time.sleep(STEP_SECONDS)


def flat(deck):
    return [("set_eq", {"deck": deck, "band": band, "value": 0.5}) for band in BANDS] + [("set_filter", {"deck": deck, "position": 0.5})]


def wait_for_stems(deck):
    """True once a stem can be set; the level asked for is the one it has."""
    deadline = time.monotonic() + STEMS_WAIT_SECONDS
    while True:
        try:
            call("set_stem", deck=deck, stem="vocals", muted=False)
            return True
        except StepFailed:
            if time.monotonic() > deadline:
                return False
            time.sleep(5)


def fade(start, end):
    for i in range(1, FADE_STEPS + 1):
        call("set_crossfader", position=start + (end - start) * i / FADE_STEPS)
        time.sleep(1)


def run(first, second):
    playing = [deck["deck"] for deck in call("get_state")["decks"] if deck["playing"]]
    if playing:
        print(f"not starting: deck {playing[0]} is playing", file=sys.stderr)
        return 2
    songs = {1: find(first, 1), 2: find(second, 2)}
    for deck, song in songs.items():
        print(f"deck {deck}: {song['artist']} - {song['title']}")
        call("load_track", deck=deck, file_path=song["file_path"])
        deck_with_bars(deck)
        call("seek", deck=deck, bar=0)
        call("set_volume", deck=deck, value=1)
        for tool, arguments in flat(deck):
            call(tool, **arguments)
    print("waiting for the stems (the first time a song is split takes a while)")
    stems = wait_for_stems(1) and wait_for_stems(2)
    print("stems ready" if stems else "no stems: leaving that step out")
    call("sync", deck=2)
    call("set_crossfader", position=0)

    print("listen:")
    step("deck 1 alone", ("play", {"deck": 1}))
    step("bass out", ("set_eq", {"deck": 1, "band": "low", "value": 0}))
    step("bass back, highs out", ("set_eq", {"deck": 1, "band": "low", "value": 0.5}), ("set_eq", {"deck": 1, "band": "high", "value": 0}))
    step("low-pass filter", ("set_eq", {"deck": 1, "band": "high", "value": 0.5}), ("set_filter", {"deck": 1, "position": 0.25}))
    step("filter off, 4-beat loop", ("set_filter", {"deck": 1, "position": 0.5}), ("set_loop", {"deck": 1, "beats": 4}))
    step("loop off", ("exit_loop", {"deck": 1}))
    if stems:
        step("vocals out", ("set_stem", {"deck": 1, "stem": "vocals", "muted": True}))
        step("drums only", ("set_stem", {"deck": 1, "stem": "instrumental", "muted": True}))
        step("everything back", ("set_stem", {"deck": 1, "stem": "vocals", "muted": False}), ("set_stem", {"deck": 1, "stem": "instrumental", "muted": False}))
    step("deck 2 comes in without bass", ("set_eq", {"deck": 2, "band": "low", "value": 0}), ("play", {"deck": 2}), ("set_crossfader", {"position": 0.5}))
    step("the bass moves over", ("set_eq", {"deck": 1, "band": "low", "value": 0}), ("set_eq", {"deck": 2, "band": "low", "value": 0.5}))
    print("  the crossfader goes to deck 2", flush=True)
    fade(0.5, 1)
    step("deck 2 alone", ("pause", {"deck": 1}))
    call("pause", deck=2)
    for deck in songs:
        for tool, arguments in flat(deck):
            call(tool, **arguments)
    print("done")
    return 0


def main():
    if len(sys.argv) != 3 or not all(text.strip() for text in sys.argv[1:]):
        print('usage: python3 tools/mcp-demo/two_deck_mix.py "<first song>" "<second song>"', file=sys.stderr)
        return 2
    try:
        return run(*sys.argv[1:])
    except StepFailed as failure:
        print(f"stopped: {failure}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
