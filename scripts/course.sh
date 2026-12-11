#!/usr/bin/env bash
# Course helper. Works on macOS, Linux and Git Bash on Windows.
# Usage: scripts/course.sh <command> [module] [extra]     (run "scripts/course.sh help")
# The Makefile wraps these same commands: `make test M=07` == `scripts/course.sh test 07`.
set -euo pipefail
cd "$(dirname "$0")/.."

export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1 TESTINGPLATFORM_TELEMETRY_OPTOUT=1

CAPSTONE_API=capstone/src/TaskTracker.Api
CAPSTONE_TESTS=capstone/tests/TaskTracker.Api.Tests

die() { echo "error: $*" >&2; exit 1; }

# "7", "07" or "07-dependency-injection" -> modules/07-dependency-injection
module_dir() {
  local m="${1:-}"
  [ -n "$m" ] || die "which module? e.g. 07  (see: scripts/course.sh list)"
  m="${m%%-*}"
  [[ "$m" =~ ^[0-9]+$ ]] || die "module must be a number like 07, got '$1'"
  local dir
  dir=$(printf 'modules/%02d-' "$((10#$m))")
  dir=$(ls -d "$dir"*/ 2>/dev/null | head -1)
  [ -n "$dir" ] || die "no module numbered '$1' (see: scripts/course.sh list)"
  echo "${dir%/}"
}

# Prints "passed total" for one test project. Extra args go to dotnet test.
counts() {
  local out
  out=$(dotnet test --project "$@" 2>&1 || true)
  local total passed
  total=$(echo "$out" | sed -n 's/^ *total: *\([0-9]*\).*/\1/p' | tail -1)
  passed=$(echo "$out" | sed -n 's/^ *succeeded: *\([0-9]*\).*/\1/p' | tail -1)
  if [ -z "$total" ]; then echo "$out" | tail -20 >&2; die "could not run tests for $1 (build error above?)"; fi
  echo "${passed:-0} $total"
}

cmd="${1:-help}"; shift || true

case "$cmd" in
  help)
    cat <<'TXT'
Course commands (make <target> M=NN   or   scripts/course.sh <command> NN)

  Studying a module
    list                 list the modules
    examples M=07        run the module's examples (should be green)
    test M=07            run the tests against YOUR code in Exercises/
    test M=07 EX=3       only exercise 3 of that module
    solutions M=07       run the same tests against the reference Solutions/
    watch M=07           re-run your exercise tests every time you save
    progress             a table of how many exercise tests pass per module

  Whole repo
    restore              restore NuGet packages
    build                build everything
    test-all             every test against your exercises (red until you finish)
    verify               every test against the reference solutions (what CI runs)
    clean                remove all build output (bin/, obj/, benchmark artifacts, local .db files)
    rebuild              clean, then build
    format               apply the .editorconfig code style
    format-check         fail if code is not formatted (CI style)
    outdated             list NuGet packages with newer versions
    vulnerable           list packages with known vulnerabilities (the npm audit of .NET)
    info                 show the SDK in use

  Capstone
    run                  start the Task tracker API on http://localhost:5080
    capstone-test        run the capstone's tests
    docker-build         build the capstone container image
    docker-up            run it with docker compose on http://localhost:8080

  Performance (module 15)
    bench                run the benchmarks in Release  (BENCH='*Hex*' to filter)
TXT
    ;;

  list)
    for d in modules/[0-9][0-9]-*/; do
      printf '  %s  %s\n' "$(basename "$d" | cut -c1-2)" "$(head -1 "$d/README.md" | sed 's/^# [0-9]* · //')"
    done
    ;;

  examples)   dotnet test --project "$(module_dir "${1:-}")" --filter-namespace "*.Examples" ;;
  solutions)  dotnet test --project "$(module_dir "${1:-}")" -p:UseSolutions=true ;;
  watch)      dotnet watch test --project "$(module_dir "${1:-}")" ;;
  test)
    dir=$(module_dir "${1:-}")
    if [ -n "${2:-}" ]; then dotnet test --project "$dir" --filter-method "*.Ex${2}*"
    else dotnet test --project "$dir"; fi
    ;;

  progress)
    echo "Building..."
    dotnet build >/dev/null 2>&1 || die "build failed: run 'make build' to see why"
    printf '\n  %-34s %s\n' "module" "exercise tests passing"
    done_total=0; all_total=0
    for d in modules/[0-9][0-9]-*/; do
      d="${d%/}"
      read -r passed total < <(counts "$d" --no-build --filter-namespace "*.Tests")
      mark=" "; [ "$passed" = "$total" ] && mark="✓"
      printf '  %s %-32s %3d / %-3d\n' "$mark" "$(basename "$d")" "$passed" "$total"
      done_total=$((done_total + passed)); all_total=$((all_total + total))
    done
    printf '\n  %-34s %3d / %-3d (%d%%)\n' "total" "$done_total" "$all_total" "$((all_total ? done_total * 100 / all_total : 0))"
    ;;

  restore)       dotnet restore ;;
  build)         dotnet build ;;
  test-all)      dotnet test ;;
  verify)        dotnet build -p:UseSolutions=true && dotnet test --no-build -p:UseSolutions=true ;;
  rebuild)       "$0" clean && dotnet build ;;
  format)        dotnet format ;;
  format-check)  dotnet format --verify-no-changes ;;
  outdated)      dotnet list package --outdated ;;
  vulnerable)    dotnet list package --vulnerable --include-transitive ;;
  info)          dotnet --version && dotnet --list-sdks ;;

  clean)
    # Deleting bin/ and obj/ is the reliable "clean" in .NET (like rm -rf dist node_modules/.cache).
    find . -type d \( -name bin -o -name obj -o -name BenchmarkDotNet.Artifacts -o -name TestResults \) \
         -not -path './.git/*' -prune -exec rm -rf {} +
    find . -type f \( -name '*.db' -o -name '*.db-shm' -o -name '*.db-wal' \) -not -path './.git/*' -delete
    echo "Clean."
    ;;

  run)            dotnet run --project "$CAPSTONE_API" ;;
  capstone-test)  dotnet test --project "$CAPSTONE_TESTS" ;;
  docker-build)   docker build -f capstone/Dockerfile -t tasktracker-api . ;;
  docker-up)      docker compose -f capstone/docker-compose.yml up --build ;;

  bench)
    if [ -n "${1:-}" ]; then dotnet run -c Release --project modules/15-performance/Benchmarks -- --filter "$1"
    else dotnet run -c Release --project modules/15-performance/Benchmarks -- --filter '*'; fi
    ;;

  *) die "unknown command '$cmd' (try: scripts/course.sh help)" ;;
esac
