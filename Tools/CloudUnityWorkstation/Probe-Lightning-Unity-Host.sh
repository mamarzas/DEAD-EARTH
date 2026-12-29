#!/usr/bin/env bash
# Read-only eligibility probe for a possible Lightning AI GPU Unity Desktop.
# Does not install packages, download Unity, launch a GPU, expose ports, or modify the repo.

set -Eeuo pipefail

FAILED=0
FAILURES=""
WARNINGS=""
fail() {
  printf 'BLOCKER: %s\n' "$1"
  FAILED=1
  FAILURES="$FAILURES"$'\n'"$1"
}
warn() {
  printf 'WARNING: %s\n' "$1"
  WARNINGS="$WARNINGS"$'\n'"$1"
}

printf 'DEAD-EARTH / Lightning Unity host preflight\n'
printf 'UTC: %s\n' "$(date -u +%Y-%m-%dT%H:%M:%SZ)"
printf 'Host: %s / %s\n' "$(uname -s)" "$(uname -m)"

if [[ "$(uname -s)" != "Linux" ]]; then fail "Host OS is not Linux."; fi
if [[ "$(uname -m)" != "x86_64" ]]; then fail "CPU architecture is not x86_64."; fi

OS_ID=unknown
OS_VERSION=unknown
OS_PRETTY=unknown
if [[ -r /etc/os-release ]]; then
  # shellcheck disable=SC1091
  . /etc/os-release
  OS_ID="$ID"
  OS_VERSION="$VERSION_ID"
  OS_PRETTY="$PRETTY_NAME"
  printf 'OS: %s\n' "$OS_PRETTY"
  if [[ "$OS_ID" != "ubuntu" || ( "$OS_VERSION" != "24.04" && "$OS_VERSION" != "26.04" ) ]]; then
    fail "Unity 6000.7 Linux Desktop requires Ubuntu 24.04 or 26.04; detected $OS_ID $OS_VERSION."
  fi
else
  fail "/etc/os-release is unavailable."
fi

CPU_CORES="$(getconf _NPROCESSORS_ONLN 2>/dev/null || nproc 2>/dev/null || printf '0')"
RAM_KIB="$(awk '/MemTotal/ {print $2}' /proc/meminfo 2>/dev/null || printf '0')"
RAM_GIB="$(awk -v k="$RAM_KIB" 'BEGIN {printf "%.1f", k/1024/1024}')"
printf 'CPU cores: %s\nRAM: %s GiB\n' "$CPU_CORES" "$RAM_GIB"
if (( CPU_CORES < 4 )); then fail "Fewer than 4 CPU cores are visible."; fi
if (( RAM_KIB < 16*1024*1024 )); then fail "Less than 16 GiB RAM is visible; below the project's preferred minimum."; fi
if (( RAM_KIB < 32*1024*1024 )); then warn "RAM is below the preferred 32 GiB target for heavy Unity environment imports."; fi

FREE_KIB="$(df -Pk "$HOME" | awk 'NR==2 {print $4}')"
FREE_GIB="$(awk -v k="$FREE_KIB" 'BEGIN {printf "%.1f", k/1024/1024}')"
printf 'Home filesystem free: %s GiB\n' "$FREE_GIB"
if (( FREE_KIB < 20*1024*1024 )); then fail "Less than 20 GiB free under the Studio home filesystem."; fi
warn "Lightning includes only the first 10 GB of storage without charge; inspect the account storage meter before installing Unity or generating Library data."

CONTAINER=false
CONTAINER_REASON=""
if [[ -e /.dockerenv || -e /run/.containerenv ]]; then
  CONTAINER=true
  CONTAINER_REASON="container marker file detected"
elif command -v systemd-detect-virt >/dev/null 2>&1; then
  VIRT_CONTAINER="$(systemd-detect-virt --container 2>/dev/null || true)"
  if [[ -n "$VIRT_CONTAINER" && "$VIRT_CONTAINER" != "none" ]]; then
    CONTAINER=true
    CONTAINER_REASON="systemd-detect-virt reports $VIRT_CONTAINER"
  fi
elif grep -Eqi '(/docker/|/kubepods/|/containerd/|/libpod/|/lxc/)' /proc/1/cgroup /proc/self/mountinfo 2>/dev/null; then
  CONTAINER=true
  CONTAINER_REASON="container runtime marker in cgroup or mountinfo"
fi
if [[ "$CONTAINER" == true ]]; then
  printf 'Container detected: yes (%s)\n' "$CONTAINER_REASON"
  fail "Unity 6000.7 Desktop Editor is not supported in a container/emulation/compatibility layer."
else
  printf 'Container detected: no obvious marker (not a formal support certification).\n'
fi

GPU_ROWS=""
if command -v nvidia-smi >/dev/null 2>&1; then
  GPU_ROWS="$(nvidia-smi --query-gpu=name,driver_version,memory.total --format=csv,noheader 2>/dev/null || true)"
fi
if [[ -n "$GPU_ROWS" ]]; then
  printf 'NVIDIA GPU:\n%s\n' "$GPU_ROWS"
  FIRST_GPU="$(printf '%s\n' "$GPU_ROWS" | head -n1)"
  VRAM_MIB="$(printf '%s\n' "$FIRST_GPU" | awk -F',' '{gsub(/[^0-9.]/,"",$3); print int($3)}')"
  if [[ -z "$VRAM_MIB" || "$VRAM_MIB" -lt 8192 ]]; then
    fail "No NVIDIA GPU with at least 8 GiB VRAM is visible."
  elif [[ "$VRAM_MIB" -lt 16384 ]]; then
    warn "GPU VRAM is below the preferred 16 GiB for DEAD-EARTH."
  fi
else
  fail "nvidia-smi cannot report an NVIDIA GPU and driver; CPU-only Studio is not a Unity rendering host."
fi

DESKTOP_MISSING=""
if ! command -v Xorg >/dev/null 2>&1; then DESKTOP_MISSING="$DESKTOP_MISSING Xorg"; fi
if ! command -v gnome-session >/dev/null 2>&1; then DESKTOP_MISSING="$DESKTOP_MISSING GNOME-session"; fi
if ! command -v x11vnc >/dev/null 2>&1; then DESKTOP_MISSING="$DESKTOP_MISSING x11vnc"; fi
if ! command -v websockify >/dev/null 2>&1; then DESKTOP_MISSING="$DESKTOP_MISSING websockify/noVNC-gateway"; fi
if [[ -n "$DESKTOP_MISSING" ]]; then
  printf 'Desktop packages missing:%s\n' "$DESKTOP_MISSING"
  warn "A supported GNOME/X11 desktop and a protected browser-streaming layer are not installed yet. This probe does not install them."
else
  printf 'Desktop packages: Xorg, GNOME session, x11vnc and websockify detected.\n'
fi

printf 'Sudo available: '
if [[ "$EUID" -eq 0 ]] || (command -v sudo >/dev/null 2>&1 && sudo -n true >/dev/null 2>&1); then
  printf 'yes\n'
else
  printf 'no\n'
  warn "System package installation may be blocked because root/non-interactive sudo is unavailable."
fi

printf '\n--- Result ---\n'
if (( FAILED )); then
  printf 'STATUS: NOT A QUALIFIED UNITY DESKTOP HOST\n'
else
  printf 'STATUS: CANDIDATE HOST — NOT YET VALIDATED\n'
  printf 'This only confirms basic OS/CPU/RAM/GPU/container eligibility. It does NOT prove Unity Editor launch, hardware OpenGL/Vulkan rendering, Play Mode, or browser streaming.\n'
fi
while IFS= read -r item; do [[ -n "$item" ]] && printf 'WARNING: %s\n' "$item"; done <<< "$WARNINGS"

# Machine-readable report stored outside the Git checkout.
REPORT_DIR="$HOME/.local/state/dead-earth"
mkdir -p "$REPORT_DIR"
REPORT_PATH="$REPORT_DIR/lightning-unity-host-probe.json"
export REPORT_PATH CONTAINER CONTAINER_REASON CPU_CORES RAM_GIB FREE_GIB GPU_ROWS DESKTOP_MISSING
export PROBE_OS="$OS_PRETTY" PROBE_ARCH="$(uname -m)"
export PROBE_FAILURES="$FAILURES" PROBE_WARNINGS="$WARNINGS"
python3 - <<'PY'
import json
import os
from datetime import datetime, timezone
from pathlib import Path

def lines(name):
    return [line for line in os.environ.get(name, "").splitlines() if line]

payload = {
    "timestampUtc": datetime.now(timezone.utc).isoformat(),
    "os": os.environ.get("PROBE_OS"),
    "architecture": os.environ.get("PROBE_ARCH"),
    "cpuCores": int(os.environ.get("CPU_CORES", "0")),
    "ramGiB": float(os.environ.get("RAM_GIB", "0")),
    "homeFreeGiB": float(os.environ.get("FREE_GIB", "0")),
    "containerDetected": os.environ.get("CONTAINER") == "true",
    "containerReason": os.environ.get("CONTAINER_REASON") or None,
    "nvidiaGpuQuery": lines("GPU_ROWS"),
    "desktopPackagesMissing": os.environ.get("DESKTOP_MISSING", "").split(),
    "blockers": lines("PROBE_FAILURES"),
    "warnings": lines("PROBE_WARNINGS"),
    "result": "not-qualified" if lines("PROBE_FAILURES") else "candidate-not-validated",
    "runtimeValidation": "not-performed",
}
path = Path(os.environ["REPORT_PATH"])
path.parent.mkdir(parents=True, exist_ok=True)
path.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
print(f"Machine-readable report: {path}")
PY

if (( FAILED )); then exit 2; fi
