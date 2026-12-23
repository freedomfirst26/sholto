#!/usr/bin/env python3
"""Drives a running Sholto over its MCP socket, without Claude: finds a track, loads it on deck 2, sets a hot cue at
the drop and mixes it in. Usage: python3 tools/mcp-demo/demo.py "<search text>"

Exit code: 0 done, 1 a step failed, 2 not started (wrong usage, or a deck is already playing)."""
import json
import os
import socket
import sys
import time

REPLY_TIMEOUT_SECONDS = 50  # above the app's own 45 s limit on a call
GRID_WAIT_SECONDS = 60      # a track Sholto has not analysed yet gets its bars some time after it loads
FALLBACK_BAR = 32
CROSSFADER_STEPS = 4
STEP_SECONDS = 2
PADS = 8


class StepFailed(Exception):
    """A step's error, in words for the person at the terminal."""


def socket_path():
    """The same three-step rule as the app and the bridge. An empty variable counts as unset."""
    if os.environ.get("SHOLTO_MCP_SOCKET"):
        return os.environ["SHOLTO_MCP_SOCKET"]
    if os.environ.get("XDG_RUNTIME_DIR"):
        return os.path.join(os.environ["XDG_RUNTIME_DIR"], "sholto", "mcp.sock")
    config = os.environ.get("XDG_CONFIG_HOME") or os.path.join(os.path.expanduser("~"), ".config")
    return os.path.join(config, "sholto", "run", "mcp.sock")


def ask(request):
    """One connection: writes the request line, reads the reply line."""
    path = socket_path()
    with socket.socket(socket.AF_UNIX, socket.SOCK_STREAM) as client:
        client.settimeout(REPLY_TIMEOUT_SECONDS)
        try:
            client.connect(path)
        except OSError as error:
            raise StepFailed(
                f'Sholto is not reachable on {path} ({error}). Start it with "Features": {{ "Mcp": true }} '
                "in ~/.config/sholto/settings.json.") from error
        try:
            client.sendall(json.dumps({"v": 1, **request}).encode() + b"\n")
            with client.makefile("rb") as replies:
                line = replies.readline()
        except OSError as error:
            raise StepFailed(f"Sholto did not answer: {error}") from error
    if not line:
        raise StepFailed("Sholto closed the connection without answering")
    reply = json.loads(line)
    if not reply["ok"]:
        raise StepFailed(reply["error"])
    return reply


def call(tool, **arguments):
    reply = ask({"op": "call", "name": tool, "arguments": arguments})
    if reply["isError"]:
        raise StepFailed(f"{tool}: {reply['result'].get('error')}")
    return reply["result"]


def describe(deck):
    title = deck["track"]["title"] if deck["track"] else "(empty)"
    playing = "playing" if deck["playing"] else "stopped"
    return f"deck {deck['deck']}: {title}, {deck['position_seconds'] or 0:.1f} s, {playing}"


def deck_with_bars(number):
    """The deck once its beat grid is there ("bar" is null until then), or as it is when the wait runs out."""
    deadline = time.monotonic() + GRID_WAIT_SECONDS
    while True:
        deck = call("get_state", deck=number)["deck"]
        if deck["bar"] is not None or time.monotonic() > deadline:
            return deck
        time.sleep(0.5)


def run(text):
    print(f"list: {len(ask({'op': 'list'})['tools'])} tools")

    decks = call("get_state")["decks"]
    print("get_state: " + "; ".join(describe(deck) for deck in decks))
    playing = [deck["deck"] for deck in decks if deck["playing"]]
    if playing:
        print(f"not starting: deck {playing[0]} is playing, and this demo moves the crossfader and loads deck 2", file=sys.stderr)
        return 2

    tracks = call("search_library", query=text, for_deck=2)["tracks"]
    print(f"search_library: {len(tracks)} rows")
    for track in tracks:
        print(f"  {track['artist']} - {track['title']} ({track['bpm'] or 0:.0f} BPM, {track['key'] or 'no key'})")
    if not tracks:
        raise StepFailed(f"nothing in the library matches '{text}'")

    print(f"load_track: {call('load_track', deck=2, file_path=tracks[0]['file_path'])['note']}, {tracks[0]['title']}")

    deck = deck_with_bars(2)
    drop = next((section["start_bar"] for section in deck["sections"] if section["kind"] == "drop"), None)
    bar = FALLBACK_BAR if drop is None else drop
    print(f"get_state: {'no drop found, using' if drop is None else 'first drop at'} bar {bar}")

    print(f"seek: {call('seek', deck=2, bar=bar)['note']}")
    taken = {cue["pad"] for cue in deck["hot_cues"]}
    pad = next((pad for pad in range(1, PADS + 1) if pad not in taken), None)
    if pad is None:
        raise StepFailed("deck 2 has no free hot cue pad")
    print(f"set_hot_cue: {call('set_hot_cue', deck=2, pad=pad, name='drop')['note']}")

    print(f"seek: {call('seek', deck=2, bar=0)['note']}")
    print(f"set_crossfader: {call('set_crossfader', position=0)['mixer']['crossfader']}")
    print(f"play: {call('play', deck=2)['note']}")

    for step in range(1, CROSSFADER_STEPS + 1):
        time.sleep(STEP_SECONDS)
        print(f"set_crossfader: {call('set_crossfader', position=step / CROSSFADER_STEPS)['mixer']['crossfader']}")

    print("get_state: " + "; ".join(describe(deck) for deck in call("get_state")["decks"]))
    return 0


def main():
    if len(sys.argv) != 2 or not sys.argv[1].strip():
        print('usage: python3 tools/mcp-demo/demo.py "<search text>"', file=sys.stderr)
        return 2
    try:
        return run(sys.argv[1])
    except StepFailed as failure:
        print(f"stopped: {failure}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())
