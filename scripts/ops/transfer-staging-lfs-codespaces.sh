#!/usr/bin/env bash
# DEAD-EARTH: one-time Git LFS payload migration from the private staging repo.
# Transfers LFS objects only. Never pushes Git refs or modifies source files.
set -Eeuo pipefail
umask 077

readonly SOURCE_REPO="mamarzas/DEAD-EARTH-ASSET-STAGING"
readonly DEST_REPO="mamarzas/DEAD-EARTH"
readonly EXPECTED_FILES=29
readonly EXPECTED_BYTES=1642106429
readonly ROOT="$(mktemp -d "${TMPDIR:-/tmp}/dead-earth-lfs-transfer.XXXXXX")"
readonly SOURCE_DIR="$ROOT/source"
readonly DEST_DIR="$ROOT/destination"

log() { printf '[dead-earth-lfs] %s\n' "$*"; }
die() { log "ERROR: $*"; log "Diagnostic workspace retained at: $ROOT"; exit 1; }

trap 'rc=$?; if [[ $rc -ne 0 ]]; then log "FAILED at line $LINENO (exit $rc); diagnostics: $ROOT"; fi' EXIT

command -v gh >/dev/null 2>&1 || die "GitHub CLI (gh) is missing."
command -v git >/dev/null 2>&1 || die "git is missing."
gh auth status >/dev/null 2>&1 || die "GitHub CLI is not authenticated in this Codespace."
gh auth setup-git >/dev/null 2>&1 || die "Could not configure Git credential helper."

log "Checking least-privilege access to source and destination repositories."
gh api "repos/$SOURCE_REPO" --jq '.private and .default_branch == "main"' >/dev/null \
  || die "Source repository is not readable or unexpected."
gh api "repos/$DEST_REPO" --jq '.default_branch == "main"' >/dev/null \
  || die "Destination repository is not readable or unexpected."

if ! git lfs version >/dev/null 2>&1; then
  log "Installing Git LFS."
  sudo apt-get update -qq
  sudo apt-get install -y git-lfs
fi
git lfs version >/dev/null 2>&1 || die "Git LFS installation failed."

log "Cloning source Git tree without hydrating LFS on checkout."
GIT_LFS_SKIP_SMUDGE=1 git clone --no-checkout "https://github.com/$SOURCE_REPO.git" "$SOURCE_DIR" \
  || die "Could not clone private staging repository."
git -C "$SOURCE_DIR" lfs install --local >/dev/null
git -C "$SOURCE_DIR" fetch --all --tags >/dev/null \
  || die "Could not fetch source Git refs."
git -C "$SOURCE_DIR" lfs fetch --all origin \
  || die "Could not fetch all source LFS objects."
git -C "$SOURCE_DIR" checkout main >/dev/null 2>&1 \
  || die "Could not check out source main."
git -C "$SOURCE_DIR" lfs checkout >/dev/null \
  || die "Could not hydrate source LFS payloads."

SOURCE_COUNT="$(find "$SOURCE_DIR/SourceAssets" -maxdepth 1 -type f | wc -l | tr -d ' ')"
SOURCE_BYTES="$(find "$SOURCE_DIR/SourceAssets" -maxdepth 1 -type f -printf '%s\n' | awk '{s+=$1} END {printf "%.0f", s}')"
[[ "$SOURCE_COUNT" == "$EXPECTED_FILES" ]] || die "Expected $EXPECTED_FILES source files; found $SOURCE_COUNT."
[[ "$SOURCE_BYTES" == "$EXPECTED_BYTES" ]] || die "Expected $EXPECTED_BYTES source bytes; found $SOURCE_BYTES."

python3 - "$SOURCE_DIR/SourceAssets" <<'PY'
from pathlib import Path
import sys
root = Path(sys.argv[1])
files = sorted(p for p in root.iterdir() if p.is_file())
pointers = [p.name for p in files if p.open("rb").read(200).startswith(b"version https://git-lfs.github.com/spec/v1")]
if pointers:
    raise SystemExit("Unhydrated source LFS pointers remain: " + ", ".join(pointers))
PY

(cd "$SOURCE_DIR" && sha256sum --check SHA256SUMS.txt >"$ROOT/source-sha256.log" 2>&1) \
  || { cat "$ROOT/source-sha256.log"; die "Source SHA-256 manifest failed."; }
log "SOURCE VERIFIED: $SOURCE_COUNT files; $SOURCE_BYTES bytes; 29/29 SHA-256 checks passed."

log "Previewing destination LFS upload."
git -C "$SOURCE_DIR" remote add destination "https://github.com/$DEST_REPO.git"
git -C "$SOURCE_DIR" lfs push --all --dry-run destination \
  >"$ROOT/lfs-push-dry-run.log" 2>&1 \
  || { tail -n 40 "$ROOT/lfs-push-dry-run.log"; die "LFS upload dry-run failed."; }

log "Uploading LFS objects only; no Git refs will be pushed."
git -C "$SOURCE_DIR" lfs push --all destination \
  >"$ROOT/lfs-push.log" 2>&1 \
  || { tail -n 60 "$ROOT/lfs-push.log"; die "LFS object upload failed."; }
git -C "$SOURCE_DIR" remote remove destination
log "LFS upload command completed."

log "Cloning destination with smudge disabled for independent verification."
GIT_LFS_SKIP_SMUDGE=1 git clone --depth=1 "https://github.com/$DEST_REPO.git" "$DEST_DIR" \
  || die "Could not clone canonical repository for verification."
git -C "$DEST_DIR" lfs install --local >/dev/null
git -C "$DEST_DIR" lfs fetch origin refs/heads/main \
  || die "Could not fetch objects back from canonical LFS endpoint."
git -C "$DEST_DIR" lfs checkout >/dev/null \
  || die "Could not hydrate canonical destination files."

DEST_ASSETS="$DEST_DIR/AssetStaging/SourceAssets"
DEST_COUNT="$(find "$DEST_ASSETS" -maxdepth 1 -type f | wc -l | tr -d ' ')"
DEST_BYTES="$(find "$DEST_ASSETS" -maxdepth 1 -type f -printf '%s\n' | awk '{s+=$1} END {printf "%.0f", s}')"
[[ "$DEST_COUNT" == "$EXPECTED_FILES" ]] || die "Expected $EXPECTED_FILES destination files; found $DEST_COUNT."
[[ "$DEST_BYTES" == "$EXPECTED_BYTES" ]] || die "Expected $EXPECTED_BYTES destination bytes; found $DEST_BYTES."

python3 - "$DEST_ASSETS" <<'PY'
from pathlib import Path
import sys
root = Path(sys.argv[1])
files = sorted(p for p in root.iterdir() if p.is_file())
pointers = [p.name for p in files if p.open("rb").read(200).startswith(b"version https://git-lfs.github.com/spec/v1")]
if pointers:
    raise SystemExit("Unhydrated destination LFS pointers remain: " + ", ".join(pointers))
PY

(cd "$DEST_DIR/AssetStaging" && sha256sum --check SHA256SUMS.txt >"$ROOT/destination-sha256.log" 2>&1) \
  || { cat "$ROOT/destination-sha256.log"; die "Destination SHA-256 manifest failed."; }

log "DESTINATION VERIFIED: $DEST_COUNT files; $DEST_BYTES bytes; 29/29 SHA-256 checks passed."
log "The source repository was not modified; no Git refs were pushed."
log "Forensic audit dispatch is attempted next."

if gh workflow run asset-forensic-audit.yml --ref main --repo "$DEST_REPO" \
  >"$ROOT/forensic-dispatch.log" 2>&1; then
  cat "$ROOT/forensic-dispatch.log"
  log "Forensic audit workflow dispatched. Transfer acceptance still requires its report."
else
  log "LFS transfer and checksum verification passed, but automatic forensic audit dispatch failed:"
  tail -n 20 "$ROOT/forensic-dispatch.log"
  log "Use the GitHub Actions UI to dispatch asset-forensic-audit.yml on main."
fi

log "ALL LFS TRANSFER CHECKS PASSED. Diagnostics retained at: $ROOT"
