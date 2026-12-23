#!/usr/bin/env python3
"""Dev-only: SDR in dB of the stems in directory B against the stems in directory A, per stem (16-bit WAVs), each at
its true level: a stems.json beside the files says what every stem was divided by to fit them.
  python compare.py A/htdemucs B/htdemucs
Needs numpy only."""
import json
import sys
import wave
from pathlib import Path

import numpy as np


def read(path):
    with wave.open(str(path), "rb") as w:
        data = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32768.0
    manifest = Path(path).with_name("stems.json")
    divisor = json.loads(manifest.read_text())["divisors"][Path(path).stem] if manifest.exists() else 1.0
    return data.reshape(-1, w.getnchannels()) * divisor


a, b = sys.argv[1], sys.argv[2]
worst = None
for stem in ("drums", "bass", "other", "vocals"):
    ra, rb = read(f"{a}/{stem}.wav"), read(f"{b}/{stem}.wav")
    n = min(len(ra), len(rb))
    ra, rb = ra[:n], rb[:n]
    sdr = 10 * np.log10(np.sum(ra ** 2) / max(np.sum((ra - rb) ** 2), 1e-30))
    worst = sdr if worst is None else min(worst, sdr)
    print(f"{stem}: {sdr:.2f} dB  (lengths {len(ra)} / {len(rb)})")
print(f"worst: {worst:.2f} dB")
