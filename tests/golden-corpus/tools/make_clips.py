#!/usr/bin/env python3
"""Turns the two engines' renders of one script into files to listen to.

    make_clips.py <script.json> <csharp render.f32> <rust render.f32> --out <folder>

For each engine: the master (channels 1 and 2) and, from a four-channel render, the headphones (3 and 4), each as a
16-bit WAV, and as m4a too when ffmpeg is there. And the difference of the two, amplified so that its largest value sits
at -6 dBFS; the factor is in the file name and in amplification.txt. Identical renders give a silent difference track.
"""

import argparse
import math
import shutil
import subprocess
import sys
import wave
from pathlib import Path

import numpy as np

from render_io import apart, load, shape

RATE = 48000
DIFFERENCE_PEAK = 0.5


def write(folder, name, stereo):
    path = folder / f"{name}.wav"
    pcm = np.round(np.clip(np.nan_to_num(stereo, nan=0.0, posinf=1.0, neginf=-1.0), -1.0, 1.0) * 32767).astype("<i2")
    with wave.open(str(path), "wb") as file:
        file.setnchannels(2)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(pcm.tobytes())
    if shutil.which("ffmpeg"):
        subprocess.run(["ffmpeg", "-nostdin", "-v", "error", "-y", "-i", str(path), "-c:a", "aac", "-b:a", "256k",
                        str(path.with_suffix(".m4a"))], check=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("script", type=Path)
    parser.add_argument("csharp", type=Path)
    parser.add_argument("rust", type=Path)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args()

    channels, samples, _ = shape(args.script)
    try:
        renders = {"csharp": load(args.csharp, "<f4", samples), "rust": load(args.rust, "<f4", samples)}
    except ValueError as error:
        sys.exit(f"no clips: {error}")
    args.out.mkdir(parents=True, exist_ok=True)
    renders = {engine: render.reshape(-1, channels) for engine, render in renders.items()}
    buses = {"master": slice(0, 2)}
    if channels == 4:
        buses["headphones"] = slice(2, 4)

    notes = []
    for bus, pair in buses.items():
        for engine, render in renders.items():
            write(args.out, f"{engine}-{bus}", render[:, pair])
        a, b = renders["csharp"][:, pair], renders["rust"][:, pair]
        distance = apart(a.ravel(), b.ravel()).reshape(a.shape)
        finite = distance[np.isfinite(distance)]
        largest = float(finite.max()) if finite.size else 0.0
        factor = DIFFERENCE_PEAK / largest if largest > 0 else 1.0
        with np.errstate(invalid="ignore", over="ignore"):
            difference = (a.astype(np.float64) - b.astype(np.float64)) * factor
        difference[distance == 0] = 0.0
        # Where one side is not a number, or infinite, the difference track is at full scale.
        difference[~np.isfinite(distance)] = 1.0
        write(args.out, f"difference-{bus}-x{factor:.6g}", difference)
        if np.isfinite(distance).all() and largest == 0:
            notes.append(f"{bus}: the two renders are the same; the difference track is silent.")
        else:
            gain_db = 20 * math.log10(factor)
            notes.append(f"{bus}: difference amplified {factor:.6g} times ({gain_db:+.1f} dB); "
                         f"largest real difference {largest:.3g}.")
    (args.out / "amplification.txt").write_text("\n".join(notes) + "\n")
    print("\n".join(notes))


if __name__ == "__main__":
    main()
