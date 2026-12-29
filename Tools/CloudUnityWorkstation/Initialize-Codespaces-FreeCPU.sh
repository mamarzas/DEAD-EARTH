#!/usr/bin/env bash
# Safe, temporary CPU-only bootstrap for the DEAD-EARTH GitHub Codespaces workspace.
# This script never hydrates or pushes LFS payloads, never installs Unity, and never
# modifies tracked project files. It writes its report under the user's home directory.
set -Eeuo pipefail

readonly EXPECTED_BRANCH="feature/cloud-unity-workstation-refresh-2026-12-29"
readonly ROOT="$(git rev-parse --show-toplevel)"
readonly STATE_DIR="${XDG_STATE_HOME:-$HOME/.local/state}/dead-earth"
readonly REPORT="$STATE_DIR/codespaces-workstation-report.json"

die() {
  printf '[DEAD-EARTH Codespaces] ERROR: %s\n' "$*" >&2
  exit 2
}

cd "$ROOT"
mkdir -p "$STATE_DIR"

command -v git >/dev/null 2>&1 || die "git is missing."
command -v python3 >/dev/null 2>&1 || die "python3 is missing."
command -v dotnet >/dev/null 2>&1 || die ".NET SDK is missing."

actual_branch="$(git branch --show-current)"
[[ "$actual_branch" == "$EXPECTED_BRANCH" ]] || die "Expected branch $EXPECTED_BRANCH, found $actual_branch. No branch switch will be attempted."
git remote get-url origin | grep -Eq '^https://github\.com/mamarzas/DEAD-EARTH(\.git)?$' || die "Unexpected origin remote."

if ! command -v git-lfs >/dev/null 2>&1 && ! git lfs version >/dev/null 2>&1; then
  printf '[DEAD-EARTH Codespaces] Installing the small Git LFS client package only. No LFS objects will be fetched.\n'
  sudo apt-get update -qq
  sudo DEBIAN_FRONTEND=noninteractive apt-get install -y git-lfs
fi
git lfs version >/dev/null 2>&1 || die "Git LFS client is unavailable."
# Skip-smudge is deliberate: opening this CPU workspace must not download the
# 29 quarantined source packages or any unreviewed content.
git lfs install --local --skip-smudge >/dev/null

python3 scripts/validate_runtime_lfs_boundary.py
python3 Tools/CausalWorldMemory/cwm_reference.py Documentation/DesignData/red_bay_medical_incident.json
python3 -m unittest discover -s Tools/CausalWorldMemory -p 'test_*.py' -v
python3 -m unittest discover -s scripts/tests -p 'test_*.py' -v
python3 -m unittest discover -s Tools/tests -p 'test_*.py' -v

dotnet --version
dotnet run --configuration Release --project Tools/CSharpSyntaxGate/CSharpSyntaxGate.csproj -- .

python3 scripts/validate_repo.py

python3 - "$ROOT" "$REPORT" "$actual_branch" <<'PY'
from pathlib import Path
import json
import os
import platform
import subprocess
import sys

root = Path(sys.argv[1])
report = Path(sys.argv[2])
branch = sys.argv[3]

def command(*args):
    try:
        return subprocess.check_output(args, cwd=root, text=True, stderr=subprocess.STDOUT).strip()
    except Exception as exc:
        return f"unavailable: {exc}"

status = command("git", "status", "--porcelain")
payload = {
    "workspace": "DEAD-EARTH GitHub Codespaces Free CPU",
    "repository": "mamarzas/DEAD-EARTH",
    "branch": branch,
    "commit": command("git", "rev-parse", "HEAD"),
    "os": platform.platform(),
    "architecture": platform.machine(),
    "logical_cpus": os.cpu_count(),
    "memory": command("bash", "-lc", "free -h | sed -n '2p'"),
    "disk": command("bash", "-lc", "df -h . | tail -n 1"),
    "unity_editor_installed": False,
    "gpu_rendering_available": False,
    "lfs_mode": "skip-smudge; no LFS fetch or push performed",
    "working_tree_clean": not bool(status),
    "working_tree_status": status.splitlines() if status else [],
    "scope": "source/tests/Roslyn only; not Unity Editor, Game View, Play Mode, Android build, or GPU QA",
}
report.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
print(f"[DEAD-EARTH Codespaces] Report: {report}")
print(json.dumps(payload, indent=2))
if status:
    raise SystemExit("Working tree is not clean; do not stage or discard the changes.")
PY

printf '[DEAD-EARTH Codespaces] PASS: CPU source workstation setup and repository validation completed.\n'
printf '[DEAD-EARTH Codespaces] No Unity Editor, GPU, LFS payload transfer, push, commit, or project asset mutation was performed.\n'
