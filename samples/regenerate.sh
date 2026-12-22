#!/usr/bin/env bash
# Regenerates every sample in samples/ with ArchitectLuna itself, or checks that the committed
# output still matches what the tool produces today.
#
#   samples/regenerate.sh                     regenerate every sample (rewrites samples/<name>/<Solution>/)
#   samples/regenerate.sh minimal billing     regenerate only these samples
#   samples/regenerate.sh --check             regenerate into a temp folder and compare; exit 1 on any difference
#   samples/regenerate.sh --check --build     ...and also build each regenerated solution
#   samples/regenerate.sh --list              print the sample names
#
# Options:
#   --check        compare instead of rewriting (used by the SampleGallery tests)
#   --build        run `dotnet build` on each regenerated solution
#   --jobs N       how many samples to run at once (default: 2; each one restores packages)
#
# How a sample is produced:
#   - If samples/<name>/recipe.sh exists, it runs in an empty folder holding a copy of the
#     sample's input files (specs, steps/), with `architect-luna` on PATH.
#   - Otherwise the sample's single spec file samples/<name>/<name>.yaml is applied:
#       architect-luna apply <name>.yaml
#   Every folder the run creates (except steps/) is the sample's output and is copied back to
#   samples/<name>/, minus bin/ and obj/.
#
# Which CLI runs: ARCHITECTLUNA_CLI_PATH (path to architect-luna.dll) if set, otherwise this
# script builds src/ArchitectLuna.Cli in Release and uses that, so samples always reflect the
# code in this checkout rather than whatever version is installed globally.
#
# Classic .sln files get random project ids on every run. They are the only part of the output
# that isn't repeatable, so a regenerated .sln that differs only in those ids keeps the committed
# copy, and --check ignores them.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1

mode=write
build=false
jobs=2
one=""
names=()

while [[ $# -gt 0 ]]; do
  case "$1" in
    --check) mode=check ;;
    --build) build=true ;;
    --jobs) jobs="$2"; shift ;;
    --jobs=*) jobs="${1#--jobs=}" ;;
    --list) for d in "$SCRIPT_DIR"/*/; do basename "$d"; done; exit 0 ;;
    --one) one="$2"; shift ;;   # internal: run a single sample (used for parallel runs)
    -h|--help) sed -n '2,32p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
    -*) echo "Unknown option: $1" >&2; exit 2 ;;
    *) names+=("$1") ;;
  esac
  shift
done

# --- Resolve the CLI and put an `architect-luna` command on PATH ---------------------------
if [[ -z "${ARCHITECTLUNA_CLI_PATH:-}" ]]; then
  if [[ -z "$one" ]]; then
    echo "Building the ArchitectLuna CLI (Release)..."
    dotnet build "$REPO_ROOT/src/ArchitectLuna.Cli/ArchitectLuna.Cli.csproj" -c Release -nologo -v q >/dev/null
  fi
  export ARCHITECTLUNA_CLI_PATH="$REPO_ROOT/src/ArchitectLuna.Cli/bin/Release/net10.0/architect-luna.dll"
fi
if [[ ! -f "$ARCHITECTLUNA_CLI_PATH" ]]; then
  echo "No CLI at '$ARCHITECTLUNA_CLI_PATH'." >&2
  exit 2
fi

# --- One sample -----------------------------------------------------------------------------
# Normalizes the random project ids in a classic .sln so two runs can be compared.
normalize_sln() { sed -E 's/\{[0-9A-Fa-f]{8}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{4}-[0-9A-Fa-f]{12}\}/{GUID}/g' "$1"; }

run_one() {
  local name="$1"
  local sample="$SCRIPT_DIR/$name"
  [[ -d "$sample" ]] || { echo "No sample named '$name' (see --list)." >&2; return 2; }

  local work; work="$(mktemp -d)"
  local bin="$work/.bin"
  mkdir -p "$bin" "$work/run"
  printf '#!/usr/bin/env bash\nexec dotnet "%s" "$@"\n' "$ARCHITECTLUNA_CLI_PATH" > "$bin/architect-luna"
  chmod +x "$bin/architect-luna"

  # Inputs: every top-level file of the sample plus steps/ (generated folders are left behind).
  find "$sample" -mindepth 1 -maxdepth 1 -type f ! -name README.md -exec cp {} "$work/run/" \;
  [[ -d "$sample/steps" ]] && cp -r "$sample/steps" "$work/run/steps"

  (
    cd "$work/run"
    export PATH="$bin:$PATH"
    if [[ -f recipe.sh ]]; then
      bash ./recipe.sh
    else
      architect-luna apply "$name.yaml"
    fi
  ) || { echo "FAILED: $name (the tool exited with an error, see above)"; rm -rf "$work"; return 1; }

  local status=0
  local out
  for out in "$work"/run/*/; do
    out="${out%/}"
    local dir; dir="$(basename "$out")"
    [[ "$dir" == steps ]] && continue
    find "$out" -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +

    local committed="$sample/$dir"
    # Keep committed .sln files whose only difference is the random project ids.
    if [[ -d "$committed" ]]; then
      while IFS= read -r -d '' sln; do
        local rel="${sln#"$out"/}"
        if [[ -f "$committed/$rel" ]] && diff -q <(normalize_sln "$sln") <(normalize_sln "$committed/$rel") >/dev/null; then
          cp "$committed/$rel" "$sln"
        fi
      done < <(find "$out" -name '*.sln' -print0)
    fi

    if [[ "$build" == true ]]; then
      if ! (cd "$out" && dotnet build -nologo -v q 2>&1 | tail -n 5); then
        echo "BUILD FAILED: $name/$dir"; status=1
      fi
      find "$out" -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +
    fi

    if [[ "$mode" == check ]]; then
      if ! diff -r -x bin -x obj "$committed" "$out" >"$work/diff.txt" 2>&1; then
        echo "OUT OF DATE: samples/$name/$dir differs from what the tool generates now:"
        head -n 60 "$work/diff.txt"
        echo "Run samples/regenerate.sh $name to update it (and review the diff)."
        status=1
      else
        echo "ok: samples/$name/$dir matches"
      fi
    else
      rm -rf "$committed"
      cp -r "$out" "$committed"
      echo "regenerated: samples/$name/$dir"
    fi
  done

  # A sample whose output folder disappeared (renamed solution) leaves a stale folder behind.
  local existing
  for existing in "$sample"/*/; do
    existing="$(basename "$existing")"
    [[ "$existing" == steps || -d "$work/run/$existing" ]] && continue
    if [[ "$mode" == check ]]; then
      echo "OUT OF DATE: samples/$name/$existing is no longer produced"; status=1
    else
      rm -rf "${sample:?}/$existing"; echo "removed stale: samples/$name/$existing"
    fi
  done

  rm -rf "$work"
  return $status
}

if [[ -n "$one" ]]; then
  run_one "$one"
  exit $?
fi

if [[ ${#names[@]} -eq 0 ]]; then
  for d in "$SCRIPT_DIR"/*/; do names+=("$(basename "$d")"); done
fi

logs="$(mktemp -d)"
flags=()
[[ "$mode" == check ]] && flags+=(--check)
[[ "$build" == true ]] && flags+=(--build)

echo "Running ${#names[@]} sample(s), $jobs at a time: ${names[*]}"
printf '%s\n' "${names[@]}" | xargs -P "$jobs" -I{} bash -c \
  '"$0" --one "$1" "${@:2}" >"'"$logs"'/$1.log" 2>&1; echo $? >"'"$logs"'/$1.rc"' \
  "$0" {} ${flags[@]+"${flags[@]}"} || true

failed=()
for name in "${names[@]}"; do
  rc="$(cat "$logs/$name.rc" 2>/dev/null || echo 1)"
  echo "----- $name (exit $rc)"
  grep -E '^(ok|regenerated|removed stale|OUT OF DATE|FAILED|BUILD FAILED)' "$logs/$name.log" || true
  if [[ "$rc" != 0 ]]; then
    failed+=("$name")
    echo "  full log:"; sed 's/^/  | /' "$logs/$name.log" | tail -n 80
  fi
done
rm -rf "$logs"

if [[ ${#failed[@]} -gt 0 ]]; then
  echo "FAILED: ${failed[*]}"
  exit 1
fi
echo "All ${#names[@]} sample(s) passed."
