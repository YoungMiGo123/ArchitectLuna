#!/usr/bin/env bash
# Regenerates generated-samples/ from the specs in samples/ with ArchitectLuna itself, or checks
# that any committed output still matches what the tool produces today.
#
#   samples/regenerate.sh                     regenerate every sample (rewrites generated-samples/<Solution>/)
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
#     sample's input files (specs, features/, steps/), with `architect-luna` on PATH.
#   - Otherwise the sample's spec samples/<name>/solution.yaml is applied:
#       architect-luna apply solution.yaml
#   Every folder the run creates (except features/ and steps/) is the sample's output and is copied
#   to generated-samples/<Solution>/, minus bin/ and obj/.
#
# Which CLI runs: ARCHITECTLUNA_CLI_PATH (path to architect-luna.dll) if set, otherwise this
# script builds src/ArchitectLuna.Cli in Release and uses that, so samples always reflect the
# code in this checkout rather than whatever version is installed globally.
#
# Two things differ on every run: the random project ids in a classic .sln, and the time in an EF Core
# migration's name (and, from EF Core 11, its class name and the snapshot's LastMigrationId). Output that differs only in those keeps the committed copy's, and --check ignores them.
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
OUT_DIR="$REPO_ROOT/generated-samples"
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
    -h|--help) sed -n '2,30p' "$0" | sed 's/^# \{0,1\}//'; exit 0 ;;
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

  cp -r "$sample/." "$work/run/"
  rm -f "$work/run/README.md"
  # Solutions made in a temp folder don't see this repo's nuget.config; without it a private feed in
  # the user's own NuGet config is queried too, and can hang the restore.
  cp "$REPO_ROOT/nuget.config" "$work/nuget.config"

  (
    cd "$work/run"
    export PATH="$bin:$PATH"
    if [[ -f recipe.sh ]]; then
      bash ./recipe.sh
    else
      architect-luna apply solution.yaml
    fi
  ) || { echo "FAILED: $name (the tool exited with an error, see above)"; rm -rf "$work"; return 1; }

  local status=0
  local out
  for out in "$work"/run/*/; do
    out="${out%/}"
    local dir; dir="$(basename "$out")"
    [[ "$dir" == steps || "$dir" == features ]] && continue
    find "$out" -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +

    local committed="$OUT_DIR/$dir"
    # Keep committed .sln files whose only difference is the random project ids.
    if [[ -d "$committed" ]]; then
      while IFS= read -r -d '' sln; do
        local rel="${sln#"$out"/}"
        if [[ -f "$committed/$rel" ]] && diff -q <(normalize_sln "$sln") <(normalize_sln "$committed/$rel") >/dev/null; then
          cp "$committed/$rel" "$sln"
        fi
      done < <(find "$out" -name '*.sln' -print0)
    fi

    # Give a new migration the committed one's time: in its file name, its [Migration] attribute, its
    # class name (EF Core 11 puts the time there too) and the snapshot's LastMigrationId.
    if [[ -d "$committed" ]]; then
      while IFS= read -r -d '' migration; do
        local folder="$out/${migration#"$committed"/}"; folder="${folder%/*}"
        local old="${migration##*/}"
        local time="${old%%_*}"
        local id="${old#*_}"; id="${id%.cs}"; id="${id%.Designer}"
        for fresh in "$folder"/[0-9]*_"${old#*_}"; do
          [[ -f "$fresh" ]] || continue
          sed -E -e "s/\"[0-9]{14}_/\"${time}_/" -e "s/_[0-9]{14}_${id}( |$)/_${time}_${id}\1/" "$fresh" > "$work/migration.cs"
          rm "$fresh"
          mv "$work/migration.cs" "$folder/$old"
        done
        for snapshot in "$folder"/*ModelSnapshot.cs; do
          [[ -f "$snapshot" ]] || continue
          sed -E "s/\"[0-9]{14}_${id}\"/\"${time}_${id}\"/" "$snapshot" > "$work/snapshot.cs"
          mv "$work/snapshot.cs" "$snapshot"
        done
      done < <(find "$committed" -path '*/Migrations/*' -name '[0-9]*_*.cs' -not -path '*/obj/*' -not -path '*/bin/*' -print0)
    fi

    if [[ "$build" == true ]]; then
      if ! (cd "$out" && dotnet build -nologo -v q 2>&1 | tail -n 5); then
        echo "BUILD FAILED: $name/$dir"; status=1
      fi
      find "$out" -type d \( -name bin -o -name obj \) -prune -exec rm -rf {} +
    fi

    if [[ "$mode" == check && -z "$(git -C "$REPO_ROOT" ls-files "generated-samples/$dir")" ]]; then
      echo "ok: generated-samples/$dir is not committed, nothing to compare"
    elif [[ "$mode" == check ]]; then
      if ! diff -r -x bin -x obj "$committed" "$out" >"$work/diff.txt" 2>&1; then
        echo "OUT OF DATE: generated-samples/$dir differs from what the tool generates now:"
        head -n 60 "$work/diff.txt"
        echo "Run samples/regenerate.sh $name to update it (and review the diff)."
        status=1
      else
        echo "ok: generated-samples/$dir matches"
      fi
    else
      rm -rf "$committed"
      mkdir -p "$OUT_DIR"
      cp -r "$out" "$committed"
      echo "regenerated: generated-samples/$dir"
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
  grep -E '^(ok|regenerated|OUT OF DATE|FAILED|BUILD FAILED)' "$logs/$name.log" || true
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
