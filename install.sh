#!/bin/bash
# Sholto — build from source on Linux (Ubuntu / Mint / Pop! / Debian), then hand over to sholto-setup.
# Installs the .NET 10 SDK, publishes Sholto, sholto-stems and sholto-setup into dist/linux-x64 (and, when Rust is
# already installed, builds the experimental Rust sound engine there too), then runs
#   dist/linux-x64/sholto-setup deps      (runtime tools, GPU pack, real-time audio; options pass through)
# ./install.sh --verify runs dist/linux-x64/sholto-setup verify instead. Idempotent: safe to re-run.
set -e

# Run from the repo root no matter where the script was invoked from, so the
# dotnet restore step finds Sholto.slnx.
cd "$(dirname "$(readlink -f "$0")")"
DIST="$PWD/dist/linux-x64"

for arg in "$@"; do
    if [ "$arg" = "--verify" ]; then
        exec "$DIST/sholto-setup" verify
    fi
done

# ANSI colours — auto-disabled when stdout isn't a TTY (e.g. piped to a file).
if [ -t 1 ]; then
    BOLD=$'\033[1m'; DIM=$'\033[2m'
    GREEN=$'\033[1;32m'; CYAN=$'\033[1;36m'
    MAGENTA=$'\033[1;35m'; BLUE=$'\033[1;34m'; RESET=$'\033[0m'
else
    BOLD=''; DIM=''; GREEN=''; CYAN=''; MAGENTA=''; BLUE=''; RESET=''
fi

ok()      { echo "  ${GREEN}✓${RESET} $*"; }
info()    { echo "  ${CYAN}·${RESET} ${DIM}$*${RESET}"; }
warn()    { echo "  ${MAGENTA}!${RESET} $*"; }
section() { echo ""; echo "${MAGENTA}── $* ──────────────────────────────────────────────────${RESET}"; }

echo ""
echo "${BOLD}${BLUE}Sholto${RESET} — ${DIM}build from source${RESET}"
echo "${DIM}===============================${RESET}"

# ── 1. .NET 10 SDK ────────────────────────────────────────────────────────────
section ".NET 10 SDK"
sudo apt-get update -q

# .NET 10 sometimes isn't in the default repos. Add the Microsoft feed first.
if ! apt-cache show dotnet-sdk-10.0 >/dev/null 2>&1; then
    info "Adding Microsoft package feed for .NET 10..."
    UBUNTU_VERSION=$(grep VERSION_ID /etc/os-release | cut -d'"' -f2 | head -1)
    wget -q "https://packages.microsoft.com/config/ubuntu/${UBUNTU_VERSION}/packages-microsoft-prod.deb" -O /tmp/ms.deb
    sudo dpkg -i /tmp/ms.deb && rm /tmp/ms.deb
    sudo apt-get update -q
fi

sudo apt-get install -y dotnet-sdk-10.0
ok ".NET $(dotnet --version)"

# ── 2. NuGet restore ──────────────────────────────────────────────────────────
section "NuGet packages"
dotnet restore Sholto.slnx
ok "restored"

# ── 3. Rust sound engine (experimental, optional) ─────────────────────────────
# Off by default: Sholto plays through its built-in engine unless started with SHOLTO_AUDIO_ENGINE=native. So nothing
# here may stop the install, and Rust is not installed for you.
section "Rust sound engine (experimental, off by default)"
ENGINE="libsholto_engine.so"
# rustup installs into ~/.cargo/bin, which this shell may not have on its PATH yet.
[ -d "$HOME/.cargo/bin" ] && PATH="$PATH:$HOME/.cargo/bin"
mkdir -p "$DIST"
rm -f "$DIST/$ENGINE"   # never leave one from an earlier build beside a newer Sholto
if ! command -v cargo >/dev/null 2>&1; then
    warn "Rust is not installed, so the experimental Rust sound engine was not built."
    info "Sholto works as normal with its built-in engine. To try the Rust one, install Rust (https://rustup.rs) and run this again."
elif cargo build --release --locked --manifest-path native/Cargo.toml -p sholto-engine --target-dir native/target \
     && cp "native/target/release/$ENGINE" "$DIST/$ENGINE"; then
    ok "built → $DIST/$ENGINE"
else
    warn "The experimental Rust sound engine did not build (the messages above say why)."
    info "Carrying on: Sholto works as normal with its built-in engine."
fi

# ── 4. Release build ──────────────────────────────────────────────────────────
# Self-contained single-file publish: bundles the .NET runtime so end users
# don't need the SDK on PATH. Output goes to ./dist/linux-x64/Sholto.
section "release build"
dotnet publish src/Sholto.Host/Sholto.Host.csproj \
    -c Release -r linux-x64 --self-contained \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -o "$DIST" >/dev/null
ok "published → $DIST/Sholto"

# The stem worker: single-file, but its ONNX Runtime library stays a separate file (the GPU pack can stand in for it).
dotnet publish src/Sholto.StemWorker/Sholto.StemWorker.csproj \
    -c Release -r linux-x64 --self-contained \
    -p:PublishSingleFile=true \
    -o "$DIST" >/dev/null
ok "published → $DIST/sholto-stems"

# The installer: runtime tools, the GPU pack, the real-time group and the self-test all live in sholto-setup.
dotnet publish src/Sholto.Setup/Sholto.Setup.csproj \
    -c Release -r linux-x64 --self-contained \
    -p:PublishSingleFile=true \
    -o "$DIST" >/dev/null
ok "published → $DIST/sholto-setup"

# ── 5. Runtime dependencies ───────────────────────────────────────────────────
section "runtime dependencies"
exec "$DIST/sholto-setup" deps "$@"
