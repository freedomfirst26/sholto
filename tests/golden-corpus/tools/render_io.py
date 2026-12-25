"""Reading scripts and renders, for same_sound.py and make_clips.py."""

import json
from pathlib import Path

import numpy as np


def shape(script_path):
    """channels, samples, state values that a complete run of the script writes."""
    script = json.loads(Path(script_path).read_text())
    renders = [step["frames"] for step in script["steps"] if step["op"] == "render"]
    block = script["block_frames"]
    blocks = sum((frames + block - 1) // block for frames in renders)
    return script["channels"], sum(renders) * script["channels"], blocks * script["decks"] * 5


def load(path, dtype, count):
    """The values of a raw little-endian file that must hold exactly `count` of them. A ValueError says why not."""
    path = Path(path)
    if not path.is_file():
        raise ValueError(f"{path.name} is missing")
    size = path.stat().st_size
    wanted = count * np.dtype(dtype).itemsize
    if count <= 0 or size != wanted:
        raise ValueError(f"{path.name} has {size} bytes, not {wanted}")
    return np.fromfile(path, dtype=dtype)


def apart(a, b):
    """How far apart each pair is: 0 for equal values and for two not-a-numbers, infinite when only one side is one."""
    with np.errstate(invalid="ignore"):
        x, y = a.astype(np.float64), b.astype(np.float64)
        distance = np.abs(x - y)
    distance[(x == y) | (np.isnan(x) & np.isnan(y))] = 0.0
    distance[np.isnan(distance)] = np.inf
    return distance
