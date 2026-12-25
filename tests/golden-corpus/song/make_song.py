#!/usr/bin/env python3
"""Builds the WAV files song.json plays, from the CC0 loops in loops/. Integer arithmetic only, so every machine makes
the same bytes.

    make_song.py [--out <folder>]      (default: build/ beside this file, where song.json looks)

For each of the two songs: <name>.wav (the whole track) and <name>-{drums,vocals,bass,other}.wav.

The four "stems" are STAND-INS, NOT REAL STEM SEPARATION: they are the track cut into four frequency bands by simple
one-pole filters ("bass" the lowest, then "other", "vocals" and, at the top, "drums"). The bands add up to the track
exactly, so the stem gains move something audible, which is all the comparison needs.
"""

import argparse
import sys
import wave
from array import array
from pathlib import Path

RATE = 48000
SONGS = {
    "dnb": ["dnb-a", "dnb-a", "dnb-b", "dnb-b", "dnb-a", "dnb-b"],
    "electro": ["electro-a", "electro-a", "electro-b", "electro-b", "electro-a"],
}
# The right and left channels mix in a little of the loop from this many frames earlier, so that they differ.
LEFT_DELAY, RIGHT_DELAY = 211, 480


def read_loop(path):
    with wave.open(str(path), "rb") as file:
        if (file.getnchannels(), file.getsampwidth(), file.getframerate()) != (1, 2, RATE):
            sys.exit(f"{path}: expected mono, 16-bit, {RATE} Hz")
        samples = array("h", file.readframes(file.getnframes()))
    if sys.byteorder == "big":
        samples.byteswap()
    return samples


def write_stereo(path, left, right):
    samples = array("h", bytes(4 * len(left)))
    samples[0::2] = left
    samples[1::2] = right
    if sys.byteorder == "big":
        samples.byteswap()
    with wave.open(str(path), "wb") as file:
        file.setnchannels(2)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(samples.tobytes())


def widen(mono, delay):
    return array("h", ((3 * x + (mono[n - delay] if n >= delay else 0)) // 4 for n, x in enumerate(mono)))


def clamp(value):
    return -32768 if value < -32768 else 32767 if value > 32767 else value


def bands(samples):
    """drums, vocals, bass, other: the parts above, between and below three one-pole low passes."""
    drums, vocals, bass, other = (array("h", bytes(2 * len(samples))) for _ in range(4))
    low = middle = high = 0  # filter states, 16 bits of fraction
    for n, x in enumerate(samples):
        wide = x << 16
        low += (wide - low) >> 6  # about 120 Hz
        middle += (wide - middle) >> 3  # about 1 kHz
        high += (wide - high) >> 1  # about 5 kHz
        a, b, c = low >> 16, middle >> 16, high >> 16
        bass[n] = clamp(a)
        other[n] = clamp(b - a)
        vocals[n] = clamp(c - b)
        drums[n] = clamp(x - c)
    return {"drums": drums, "vocals": vocals, "bass": bass, "other": other}


def main():
    here = Path(__file__).resolve().parent
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--out", type=Path, default=here / "build")
    out = parser.parse_args().out
    out.mkdir(parents=True, exist_ok=True)
    for name, loops in SONGS.items():
        mono = array("h")
        for loop in loops:
            mono += read_loop(here / "loops" / f"{loop}.wav")
        left, right = widen(mono, LEFT_DELAY), widen(mono, RIGHT_DELAY)
        write_stereo(out / f"{name}.wav", left, right)
        left_bands, right_bands = bands(left), bands(right)
        for stem, part in left_bands.items():
            write_stereo(out / f"{name}-{stem}.wav", part, right_bands[stem])
        print(f"{name}: {len(mono) / RATE:.1f} s")


if __name__ == "__main__":
    main()
