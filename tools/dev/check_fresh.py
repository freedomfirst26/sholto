#!/usr/bin/env python3
"""Is the Sholto build on disk made from the source on disk? (Python 3, standard library only)

    just fresh                                    # build, then ask this
    python3 tools/dev/check_fresh.py [Release]    # ask about the Debug build, or the Release one

Compares each project's own dll in the app's output folder with the newest source file of that project. Do not go by the date
of Sholto.dll alone: a change inside a library (MainUI, App, ...) rebuilds that library's dll and leaves Sholto.dll as it was.
"""
import os
import sys

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
SOURCES = (".cs", ".axaml", ".csproj", ".json")


def newest_source(project):
    newest = (0.0, "")
    for folder, folders, files in os.walk(project):
        folders[:] = [name for name in folders if name not in ("bin", "obj")]
        for name in files:
            if name.endswith(SOURCES):
                path = os.path.join(folder, name)
                newest = max(newest, (os.path.getmtime(path), path))
    return newest


def stale(root, configuration):
    """The projects whose dll is older than their source, or None when there is no build at all."""
    output = os.path.join(root, "src", "Sholto.Host", "bin", configuration, "net10.0")
    if not os.path.exists(os.path.join(output, "Sholto.dll")):
        return None
    found = []
    for project in sorted(os.listdir(os.path.join(root, "src"))):
        dll = os.path.join(output, ("Sholto" if project == "Sholto.Host" else project) + ".dll")
        if os.path.exists(dll):
            changed, path = newest_source(os.path.join(root, "src", project))
            if changed > os.path.getmtime(dll):
                found.append((os.path.basename(dll), os.path.relpath(path, root)))
    return found


def main(argv, root=ROOT):
    configuration = argv[0] if argv else "Debug"
    found = stale(root, configuration)
    if found is None:
        print(f"There is no {configuration} build. Run: dotnet build src/Sholto.Host/Sholto.Host.csproj -c {configuration}")
        return 1
    for dll, source in found:
        print(f"STALE  {dll} is older than {source}")
    if found:
        print("What you see on screen is old code. Stop the Sholto you started, then run: "
              f"dotnet build src/Sholto.Host/Sholto.Host.csproj -c {configuration} --no-incremental")
        return 1
    print(f"The {configuration} build is made from the source on disk.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
