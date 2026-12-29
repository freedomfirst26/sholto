#!/usr/bin/env python3
"""The committed sound engine library and what it was built from (Python 3 and git only).

    python3 tools/dev/engine_lib.py check     # the file and the Rust sources both match native/prebuilt/engine.lock
    python3 tools/dev/engine_lib.py update    # write engine.lock from the file and the sources as they are now

The library is built by CI (the `native` job), downloaded from a run of it and committed; see native/README.md.
"""
import hashlib
import os
import subprocess
import sys

LIBRARY = "native/prebuilt/linux-x64/libsholto_engine.so"
LOCK = "native/prebuilt/engine.lock"
# What the library's bytes come from. As git has them (staged or committed), so line endings and build output do not count.
SOURCES = ("native/sholto-dsp", "native/sholto-engine", "native/vendor", "native/Cargo.toml", "native/Cargo.lock",
           "rust-toolchain.toml")


def source_hash(root):
    listing = subprocess.run(["git", "ls-files", "-s", "--", *SOURCES], cwd=root, capture_output=True, check=True).stdout
    return hashlib.sha256(listing).hexdigest()


def library_hash(root):
    path = os.path.join(root, LIBRARY)
    if not os.path.isfile(path):
        return None
    with open(path, "rb") as file:
        return hashlib.sha256(file.read()).hexdigest()


def read_lock(root):
    path = os.path.join(root, LOCK)
    if not os.path.isfile(path):
        return {}
    with open(path, encoding="utf-8") as file:
        return dict(line.split() for line in file if line.strip())


def problems(root):
    lock = read_lock(root)
    if not lock:
        return [f"{LOCK} is missing."]
    found = []
    library = library_hash(root)
    if library is None:
        found.append(f"{LIBRARY} is missing.")
    elif library != lock.get("library"):
        found.append(f"{LIBRARY} is not the file {LOCK} names.")
    if source_hash(root) != lock.get("source"):
        found.append("the Rust sources changed since the library was built. Commit them, start CI "
                     "(gh workflow run ci.yml --ref <branch>), take libsholto_engine from the run, put it in "
                     f"{LIBRARY} and run python3 tools/dev/engine_lib.py update.")
    return found


def update(root):
    library = library_hash(root)
    if library is None:
        print(f"{LIBRARY} is missing: put the file CI built there first.")
        return 1
    with open(os.path.join(root, LOCK), "w", encoding="utf-8") as file:
        file.write(f"library {library}\nsource {source_hash(root)}\n")
    print(f"wrote {LOCK}")
    return 0


def main(args, root="."):
    if args == ["update"]:
        return update(root)
    if args != ["check"]:
        print(__doc__, file=sys.stderr)
        return 2
    found = problems(root)
    for problem in found:
        print(problem)
    return 1 if found else 0


if __name__ == "__main__":
    top = subprocess.run(["git", "rev-parse", "--show-toplevel"], capture_output=True, text=True, check=True).stdout.strip()
    sys.exit(main(sys.argv[1:], top))
