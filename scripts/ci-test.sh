#!/usr/bin/env bash
# CI test steps, called from .github/workflows/ci.yml.
#
#   scripts/ci-test.sh parallel   every test assembly except the Timing category, four at a time
#   scripts/ci-test.sh timing     the Timing category, one assembly at a time
#
# parallel: longest assemblies first, so they are not left to the end of the run: MainUI and Audio.Tests take the
# longest. Four at a time (the runner has 4 vCPUs). The Timing category (wall-clock tests) runs alone in the
# timing pass.
#
# timing: tests that assert or log wall-clock time run alone, one assembly and one test at a time, so other tests
# do not take their CPU.
#
# No pipefail, to match the workflow's default bash -e: the assembly list below relies on grep -v exiting 1 when
# it filters nothing.
set -eu

parallel() {
  mkdir -p TestResults
  run_one() {
    name="$1"
    start=$(date +%s)
    echo "::notice::start $name at $(date +%T)"
    set +e
    dotnet test "tests/$name" -c Release --no-build --nologo --blame-hang-timeout 5m \
      --filter "Category!=Timing" \
      --logger "trx;LogFileName=$name.trx" --results-directory TestResults \
      --logger "console;verbosity=minimal" > "TestResults/$name.log" 2>&1
    code=$?
    echo "::group::$name (exit $code, $(( $(date +%s) - start )) s)"
    cat "TestResults/$name.log"
    echo "::endgroup::"
    echo "step-timing $name $(( $(date +%s) - start )) s exit $code"
    exit $code
  }
  export -f run_one
  { printf '%s\n' Sholto.App.Audio.Tests Sholto.Interface.MainUI.Tests
    ls tests | grep -E '\.(Tests|Golden)$' | grep -vxF -e Sholto.App.Audio.Tests -e Sholto.Interface.MainUI.Tests
  } | xargs -P 4 -I{} bash -c 'run_one {}'
}

timing() {
  for name in Sholto.App.Tests Sholto.Interface.MainUI.Tests Sholto.App.Audio.Tests Sholto.Interface.Bench.Tests; do
    dotnet test "tests/$name" -c Release --no-build --nologo --blame-hang-timeout 5m \
      --filter "Category=Timing" \
      --logger "trx;LogFileName=$name.timing.trx" --results-directory TestResults \
      -- xUnit.ParallelizeAssembly=false xUnit.ParallelizeTestCollections=false
  done
}

case "${1:-}" in
  parallel) parallel ;;
  timing) timing ;;
  *) echo "usage: $0 parallel|timing" >&2; exit 2 ;;
esac
