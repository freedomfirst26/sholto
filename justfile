build:
    dotnet build

# Fetch the converted Beat This! weights (81 MB) that beat detection needs, and check their SHA-256.
# Saved where Sholto looks for them: ~/.local/share/sholto/models.
beat-model:
    #!/usr/bin/env bash
    set -euo pipefail
    dir="${XDG_DATA_HOME:-$HOME/.local/share}/sholto/models"
    mkdir -p "$dir"
    curl -fL --progress-bar -o "$dir/beat-this-final0.sbm.part" https://github.com/freedomfirst26/sholto/releases/download/models-v1/beat-this-final0.sbm
    echo "a26f6d9bf7c1269062eaafc7b37515f6eae7923e09647a0c991696bdd951cf5e  $dir/beat-this-final0.sbm.part" | sha256sum -c -
    mv "$dir/beat-this-final0.sbm.part" "$dir/beat-this-final0.sbm"
    echo "Saved $dir/beat-this-final0.sbm"

# Release (the audio code runs about 6x faster) and at most 4 projects at once, to stay inside the desktop's memory:
# -m:4 caps the build (MSBuild), --max-parallel-test-modules 4 caps the test run.
test:
    dotnet build Sholto.slnx -c Release -m:4
    dotnet test --solution Sholto.slnx -c Release --no-build --max-parallel-test-modules 4

# Run one test project by folder name, e.g. just test-project Sholto.App.Audio.Tests
test-project name:
    dotnet test --project tests/{{name}} -c Release

# Quick run: no wall-clock Timing tests, and none of the slow Golden / BeatTracking assemblies
test-fast:
    #!/usr/bin/env bash
    set -euo pipefail
    for p in tests/*Tests; do
        case "$p" in *Golden*|*BeatTracking*) continue;; esac
        dotnet test --project "$p" -c Release --filter-not-trait "Category=Timing"
    done

# Code coverage of the whole suite, as Cobertura XML in each module's TestResults folder
coverage:
    dotnet test --solution Sholto.slnx -c Release --coverage --coverage-output-format cobertura

run:
    dotnet run --project src/Sholto.Host/Sholto.Host.csproj

# Build, then make sure what is on disk really is the new code (before `dotnet run --no-build` or a screenshot)
fresh:
    dotnet build src/Sholto.Host/Sholto.Host.csproj -nologo
    python3 tools/dev/check_fresh.py

# The rules of the code base, checked: layers, naming, options, colours, documents. Read the failure: it says what to do.
rules:
    dotnet test --project tests/Sholto.Architecture.Tests -c Release

# Is this branch ready to land? Run before the final push.
ready:
    python3 tools/ship/check_branch.py

watch:
    dotnet watch --project src/Sholto.Host/Sholto.Host.csproj run

# Build the Rust sound engine and copy it beside the app (which uses its C# engine when the library is not there)
native config="Debug":
    cargo build --release --manifest-path native/Cargo.toml -p sholto-engine
    mkdir -p src/Sholto.Host/bin/{{config}}/net10.0
    cp native/target/release/libsholto_engine.so src/Sholto.Host/bin/{{config}}/net10.0/

# The Rust side's checks: format, lints (warnings fail) and tests
native-test:
    cargo fmt --all --manifest-path native/Cargo.toml --check
    cargo clippy --manifest-path native/Cargo.toml --workspace --all-targets -- -D warnings
    cargo test --manifest-path native/Cargo.toml --workspace
