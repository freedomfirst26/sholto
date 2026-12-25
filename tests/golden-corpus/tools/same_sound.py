#!/usr/bin/env python3
"""Compares what the C# engine and the Rust engine rendered from scenario scripts.

    same_sound.py scripts <scripts folder> <reference folder> <candidate folder>
    same_sound.py song <song.json> <reference folder> <candidate folder>

`reference` is the C# engine's folder and `candidate` the Rust one's, each holding <name>.f32 and <name>.state.f64.
Prints markdown tables, adds them to $GITHUB_STEP_SUMMARY when that is set, and exits 1 if anything failed. A script
passes when no sample is further apart than its own level allows and its two state files are the same bytes. A missing,
empty or short render is a failure.
"""

import json
import math
import os
import sys
from pathlib import Path

import numpy as np

from render_io import apart, load, shape

TOLERANCE = {"exact": 0.0, "maths": 1e-4}
STATE_FIELDS = ["position", "playing", "loaded", "ends", "peak"]
WINDOW_SECONDS = 5
RATE = 48000


def compare(script, reference, candidate):
    """Everything one row needs. A ValueError says why the pair cannot be compared."""
    name = script.stem
    level = json.loads(script.read_text())["level"]
    tolerance = TOLERANCE[level]
    channels, samples, values = shape(script)
    a = load(reference / f"{name}.f32", "<f4", samples)
    b = load(candidate / f"{name}.f32", "<f4", samples)
    states = [load(folder / f"{name}.state.f64", "<f8", values) for folder in (reference, candidate)]

    distance = apart(a, b)
    identical = a.view("<u4") == b.view("<u4")
    differing = np.flatnonzero(~identical)

    state = "exact"
    if not np.array_equal(states[0].view("<u8"), states[1].view("<u8")):
        x, y = (s.reshape(-1, 5) for s in states)
        unequal = x.view("<u8") != y.view("<u8")
        worst = apart(x.ravel(), y.ravel()).reshape(-1, 5)
        state = "DIFFERS: " + ", ".join(
            f"{field} {worst[:, i].max():.3g}" for i, field in enumerate(STATE_FIELDS) if unequal[:, i].any())

    largest = float(distance.max())
    return {
        "level": level,
        "channels": channels,
        "largest": largest,
        "first": int(differing[0]) if differing.size else None,
        "distance": distance,
        "identical": identical,
        "state": state,
        "passed": largest <= tolerance and state == "exact",
    }


def publish(lines):
    text = "\n".join(lines) + "\n"
    print(text, flush=True)
    summary = os.environ.get("GITHUB_STEP_SUMMARY")
    if summary:
        with open(summary, "a", encoding="utf-8") as file:
            file.write(text + "\n")


def first_text(result):
    if result["first"] is None:
        return "none"
    frame, channel = divmod(result["first"], result["channels"])
    return f"{result['first']} (frame {frame}, channel {channel + 1})"


def scripts(folder, reference, candidate):
    found = sorted(p for p in folder.glob("*.json") if p.name != "script.schema.json")
    lines = ["## Same sound: scripts", "",
             "| Script | Level | Largest difference | First differing sample | State | Result |",
             "|---|---|---|---|---|---|"]
    failed = 0
    for script in found:
        try:
            r = compare(script, reference, candidate)
            row = (f"| {script.stem} | {r['level']} | {r['largest']:.3g} | {first_text(r)} | {r['state']} | "
                   f"{'pass' if r['passed'] else 'FAIL'} |")
            failed += not r["passed"]
        except Exception as error:  # one broken pair must not hide the rest
            row = f"| {script.stem} | ? | not compared | - | {error} | FAIL |"
            failed += 1
        lines.append(row)
    lines += ["", f"{len(found) - failed} of {len(found)} passed."]
    publish(lines)
    return 0 if found and not failed else 1


def decibels(distance):
    with np.errstate(over="ignore"):
        rms = math.sqrt(float(np.mean(np.square(distance))))
    return "-inf" if rms == 0 else f"{20 * math.log10(rms):.1f}"


def window_row(label, distance, identical):
    # Rounded down, so that 100 means every sample.
    percent = math.floor(int(identical.sum()) * 1_000_000 / identical.size) / 10_000
    return f"| {label} | {float(distance.max()):.3g} | {decibels(distance)} | {percent:.4f} |"


def song(script, reference, candidate):
    try:
        r = compare(script, reference, candidate)
    except Exception as error:
        publish(["## Same sound: the song", "", f"FAIL: not compared: {error}"])
        return 1
    channels, distance, identical = r["channels"], r["distance"], r["identical"]
    window = WINDOW_SECONDS * RATE * channels
    seconds = distance.size / channels / RATE
    lines = ["## Same sound: the song", "",
             "All channels together (master and headphones). RMS is of the difference, in dB below full scale.", "",
             "| Seconds | Largest difference | RMS difference, dB | Bit-identical samples, % |",
             "|---|---|---|---|"]
    for start in range(0, distance.size, window):
        end = min(start + window, distance.size)
        label = f"{start // channels // RATE} to {end / channels / RATE:g}"
        lines.append(window_row(label, distance[start:end], identical[start:end]))
    lines.append(window_row(f"**all {seconds:g}**", distance, identical))
    lines += ["", f"First differing sample: {first_text(r)}. State files: {r['state']}. "
                  f"Level `{r['level']}`: **{'pass' if r['passed'] else 'FAIL'}**."]
    publish(lines)
    return 0 if r["passed"] else 1


def main(args):
    if len(args) != 4 or args[0] not in ("scripts", "song"):
        print(__doc__, file=sys.stderr)
        return 2
    run = scripts if args[0] == "scripts" else song
    return run(*(Path(a) for a in args[1:]))


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
