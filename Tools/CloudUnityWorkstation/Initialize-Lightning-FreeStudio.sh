#!/usr/bin/env bash
# Free Lightning AI CPU Studio bootstrap for DEAD-EARTH source audits.
# This intentionally does NOT attempt to install or run the graphical Unity Editor.
# Unity Desktop Editor is not supported in containers; see the free-compute runbook.

set -Eeuo pipefail

readonly REPOSITORY_URL="https://github.com/mamarzas/DEAD-EARTH.git"
readonly REQUIRED_BRANCH="feature/cloud-unity-workstation-refresh-2026-12-29"
readonly DEFAULT_ROOT="${HOME}/DEAD-EARTH"
PROJECT_ROOT="${DEAD_EARTH_ROOT:-$DEFAULT_ROOT}"

fail() {
  printf 'ERROR: %s\n' "$*" >&2
  exit 1
}

section() {
  printf '\n========== %s ==========\n' "$*"
}

command -v git >/dev/null 2>&1 || fail "Git is required in the Lightning Studio."
command -v python3 >/dev/null 2>&1 || fail "Python 3 is required in the Lightning Studio."

# Install Git LFS from the Studio's Ubuntu package manager when missing.
# Lightning persists apt-installed system packages across Studio restarts.
if ! command -v git-lfs >/dev/null 2>&1 && ! git lfs version >/dev/null 2>&1; then
  command -v apt-get >/dev/null 2>&1 || fail "Git LFS is missing and apt-get is unavailable; install git-lfs in the Studio image."
  if [[ "${EUID}" -eq 0 ]]; then
    export DEBIAN_FRONTEND=noninteractive
    apt-get update -y
    apt-get install -y git-lfs
  elif command -v sudo >/dev/null 2>&1 && sudo -n true >/dev/null 2>&1; then
    sudo DEBIAN_FRONTEND=noninteractive apt-get update -y
    sudo DEBIAN_FRONTEND=noninteractive apt-get install -y git-lfs
  else
    fail "Git LFS is missing and this Studio user cannot install system packages. Install git-lfs through Studio package setup, then rerun."
  fi
fi
git lfs version >/dev/null 2>&1 || fail "Git LFS installation did not succeed."

[[ "$(uname -s)" == "Linux" ]] || fail "This bootstrap is only for a Linux cloud Studio."
[[ "$(uname -m)" == "x86_64" ]] || fail "Expected x86_64; found $(uname -m)."
python3 - <<'PY'
import sys
if sys.version_info < (3, 10):
    raise SystemExit(f"Python >=3.10 required; found {sys.version.split()[0]}")
print(f"Python {sys.version.split()[0]}")
PY

section "Cloud Studio capacity"
printf 'CPU cores: %s\n' "$(nproc)"
awk '/MemTotal/ {printf "RAM: %.1f GiB\n", $2/1024/1024}' /proc/meminfo
df -h "$HOME" | sed -n '1,2p'
if command -v nvidia-smi >/dev/null 2>&1; then
  nvidia-smi --query-gpu=name,memory.total --format=csv,noheader || true
else
  printf 'GPU: none visible (expected on the always-free CPU Studio).\n'
fi

section "Canonical repository checkout"
PROJECT_ROOT="$(python3 -c 'import os,sys; print(os.path.realpath(sys.argv[1]))' "$PROJECT_ROOT")"
if [[ -e "$PROJECT_ROOT" ]]; then
  [[ -d "$PROJECT_ROOT/.git" ]] || fail "Target exists but is not a Git checkout: $PROJECT_ROOT"
  TOP="$(git -C "$PROJECT_ROOT" rev-parse --show-toplevel)"
  [[ "$(python3 -c 'import os,sys; print(os.path.realpath(sys.argv[1]))' "$TOP")" == "$PROJECT_ROOT" ]] || fail "Target is not the Git root."
  ORIGIN="$(git -C "$PROJECT_ROOT" remote get-url origin)"
  [[ "$ORIGIN" =~ (^|[:/])mamarzas/DEAD-EARTH(\.git)?$ ]] || fail "Unexpected origin: $ORIGIN"
  CURRENT_BRANCH="$(git -C "$PROJECT_ROOT" branch --show-current)"
  [[ "$CURRENT_BRANCH" == "$REQUIRED_BRANCH" ]] || fail "Expected $REQUIRED_BRANCH; found $CURRENT_BRANCH. No branch switch will be attempted."
else
  mkdir -p "$(dirname "$PROJECT_ROOT")"
  GIT_LFS_SKIP_SMUDGE=1 git clone --single-branch --depth 1 --branch "$REQUIRED_BRANCH" "$REPOSITORY_URL" "$PROJECT_ROOT"
fi

cd "$PROJECT_ROOT"
# The repo intentionally contains 81 ordinary Git blobs with *.glb/*.fbx/*.bytes
# extensions even though .gitattributes marks those extensions for LFS. Installing
# Git LFS filters makes git status report them as "should have been pointers".
# This read-only audit checkout therefore uses pass-through filters and never
# smudges, cleans, fetches, migrates, or rewrites asset blobs.
git config --local filter.lfs.process ""
git config --local filter.lfs.clean cat
git config --local filter.lfs.smudge cat
git config --local filter.lfs.required false
python3 scripts/validate_runtime_lfs_boundary.py

readonly START_STATUS="$(git status --porcelain)"
[[ -z "$START_STATUS" ]] || fail "Checkout must be clean before validation."

run() {
  printf '\n+'
  printf ' %q' "$@"
  printf '\n'
  "$@"
}

section "DEAD-EARTH static validation"
run python3 Tools/CausalWorldMemory/cwm_reference.py Documentation/DesignData/red_bay_medical_incident.json
run python3 -m unittest discover -s Tools/CausalWorldMemory -p 'test_*.py' -v
run python3 -m unittest discover -s scripts/tests -p 'test_*.py' -v
run python3 -m unittest discover -s Tools/tests -p 'test_*.py' -v
run python3 scripts/audit_enemy_assets.py --target 5 --archetype-target 20
run python3 scripts/audit_character_expansion.py
run python3 scripts/validate_campaign_director_scripts.py
run python3 scripts/validate_audio_loot_design.py
run python3 scripts/validate_physiological_audio_pack.py
run python3 scripts/validate_cinematic_asset_manifest.py
run python3 scripts/validate_campaign_mission_scenes.py
run python3 scripts/validate_campaign_world_scale.py
run python3 scripts/audit_unity_structure.py
run python3 scripts/validate_repo.py --github-output "/tmp/dead-earth-readiness-$USER.txt"
run git diff --check

if command -v dotnet >/dev/null 2>&1; then
  section "Roslyn C# syntax gate"
  run dotnet run --configuration Release --project Tools/CSharpSyntaxGate/CSharpSyntaxGate.csproj -- .
else
  printf '\nNOTICE: .NET SDK not present; Roslyn C# validation is available on the free GitHub Actions runner instead.\n'
fi

section "Final repository integrity"
END_STATUS="$(git status --porcelain)"
[[ "$END_STATUS" == "$START_STATUS" ]] || {
  printf 'The validation tools changed the worktree. No automatic cleanup was attempted.\n' >&2
  git status --short >&2
  exit 3
}
printf 'PASS: static source audits completed without modifying the checkout.\n'
printf 'Branch: %s\n' "$REQUIRED_BRANCH"
printf 'Project: %s\n' "$PROJECT_ROOT"
printf 'NOTE: This is not a Unity Editor import, Play Mode, GPU rendering, Android build, or interactive game test.\n'
