#!/usr/bin/env python3
"""Checks what the pinned Rust engine rendered against the saved sound of the C# engine it replaced.

    check_reference.py <reference.sha256> <scripts folder> <song.json> <renders folder> <song renders folder>

`reference.sha256` holds the SHA-256 of every `<name>.f32` and `<name>.state.f64` the C# engine wrote, song included.
A script at level "exact" must match; one at level "maths" only warns, since another maths library can change the last
digits. A render that is missing, a script with no fingerprint and a fingerprint with no script all fail.
"""

import hashlib
import json
import sys
from pathlib import Path


def fingerprints(path):
    found = {}
    for line in Path(path).read_text().splitlines():
        digest, name = line.split()
        found[name] = digest
    return found


def check(reference, scripts, song, renders, song_renders):
    """The lines to print, errors first told apart from warnings by their GitHub prefix."""
    cases = [(p, renders) for p in sorted(Path(scripts).glob("*.json")) if p.name != "script.schema.json"]
    cases.append((Path(song), song_renders))
    expected = fingerprints(reference)
    problems = []
    for script, folder in cases:
        level = json.loads(script.read_text())["level"]
        for suffix in (".f32", ".state.f64"):
            name = script.stem + suffix
            wanted = expected.pop(name, None)
            path = Path(folder) / name
            if wanted is None:
                problems.append(f"::error::{name} has no saved fingerprint")
            elif not path.is_file():
                problems.append(f"::error::{name} was not rendered")
            elif hashlib.sha256(path.read_bytes()).hexdigest() != wanted:
                kind = "warning" if level == "maths" else "error"
                problems.append(f"::{kind}::{name} is not the saved sound (level {level})")
    problems += [f"::error::{name} has a fingerprint but no script" for name in sorted(expected)]
    return len(cases), problems


def main(args):
    if len(args) != 5:
        print(__doc__, file=sys.stderr)
        return 2
    count, problems = check(*args)
    for line in problems:
        print(line)
    errors = sum(line.startswith("::error::") for line in problems)
    print(f"{count} cases, {errors} errors, {len(problems) - errors} warnings")
    return 1 if errors or count < 2 else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
