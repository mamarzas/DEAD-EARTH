#!/usr/bin/env python3
"""Safely materialize the canonical checksum-pinned DEAD-EARTH physiological WAV pack.

This repository-side importer mirrors the existing Unity Editor installer contract.
It downloads only the exact archive URL declared by the production contract, verifies
all 16 source WAVs and the embedded manifest before writing, and never overwrites an
unknown asset. Unity .meta generation, AudioImporter settings, Play Mode and listening
QA remain the responsibility of the pinned Unity Editor.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import os
import shutil
import stat
import struct
import sys
import tempfile
import urllib.parse
import urllib.request
import wave
import zipfile
from pathlib import Path, PurePosixPath
from typing import Any

ROOT = Path(__file__).resolve().parents[1]
CONTRACT_PATH = ROOT / "Documentation/Production/DEAD_EARTH_PHYSIOLOGICAL_AUDIO_PACK_V1.json"
INSTALLER_PATH = ROOT / "Assets/Editor/PhysiologicalAudioPackInstaller.cs"
RUNTIME_PATH = ROOT / "Assets/Scripts/Audio/NeuroBodyAudio.cs"
ARCHIVE_ROOT = "DEAD_EARTH_Physiological_Audio_v1_Package/"
MAX_ARCHIVE_BYTES = 32 * 1024 * 1024
MAX_TOTAL_UNCOMPRESSED_BYTES = 32 * 1024 * 1024
MAX_WAV_BYTES = 8 * 1024 * 1024
MAX_MANIFEST_BYTES = 512 * 1024
DOWNLOAD_TIMEOUT_SECONDS = 120
EXPECTED_NAMES = {
    "BR_Calm_Nasal_Loop", "BR_PostRun_Loop", "BR_Aiming_Loop", "BR_Stealth_Loop",
    "BR_Combat_Panting_Loop", "BR_ChestWound_Loop", "BR_EnvPressure_Loop",
    "BR_DeepBreath", "BR_SuddenGasp", "BR_WaterExit_Gasp", "BR_Cough_Short",
    "BR_LiftHeavy_Exhale", "HB_Resting_60_90BPM_Loop", "HB_Active_90_120BPM_Loop",
    "HB_HighStress_120_150BPM_Loop", "HB_Critical_150_180BPM_Loop",
}


def _fail(message: str) -> None:
    raise ValueError(message)


def _sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def _is_sha256(value: Any) -> bool:
    return isinstance(value, str) and len(value) == 64 and all(
        char in "0123456789abcdef" for char in value
    )


def _safe_zip_name(name: str) -> bool:
    if not name or "\\" in name or name.startswith("/"):
        return False
    if len(name) > 512:
        return False
    path = PurePosixPath(name)
    if path.is_absolute() or any(part in ("", ".", "..") for part in path.parts):
        return False
    if any(":" in part for part in path.parts):
        return False
    return True


def _validate_zip_index(archive: zipfile.ZipFile) -> dict[str, zipfile.ZipInfo]:
    entries: dict[str, zipfile.ZipInfo] = {}
    total = 0
    for info in archive.infolist():
        if not _safe_zip_name(info.filename):
            _fail(f"Unsafe ZIP entry path: {info.filename!r}")
        if info.filename in entries:
            _fail(f"Duplicate ZIP entry detected: {info.filename}")
        if info.flag_bits & 0x1:
            _fail(f"Encrypted ZIP entries are not accepted: {info.filename}")
        mode = (info.external_attr >> 16) & 0xFFFF
        if stat.S_ISLNK(mode):
            _fail(f"Symbolic links are not accepted in the source ZIP: {info.filename}")
        if info.is_dir():
            continue
        total += info.file_size
        if total > MAX_TOTAL_UNCOMPRESSED_BYTES:
            _fail("ZIP aggregate uncompressed size exceeds 32 MiB.")
        if info.file_size > MAX_WAV_BYTES and not info.filename.endswith("manifest.json"):
            _fail(f"ZIP member exceeds the per-file size limit: {info.filename}")
        if info.compress_size == 0 and info.file_size > 0:
            _fail(f"Invalid zero-compressed-size ZIP entry: {info.filename}")
        if info.compress_size > 0 and info.file_size / info.compress_size > 2000:
            _fail(f"Suspicious ZIP compression ratio for entry: {info.filename}")
        entries[info.filename] = info
    return entries


def _read_archive_bytes(data: bytes) -> zipfile.ZipFile:
    if not isinstance(data, bytes) or len(data) < 1024 or len(data) > MAX_ARCHIVE_BYTES:
        _fail("Source archive size must be between 1 KiB and 32 MiB.")
    try:
        archive = zipfile.ZipFile(io.BytesIO(data), "r")
        bad = archive.testzip()
        if bad:
            archive.close()
            _fail(f"ZIP CRC check failed for {bad}.")
        return archive
    except zipfile.BadZipFile as exc:
        _fail(f"Source archive is not a valid ZIP file: {exc}")
    raise AssertionError("unreachable")


def _download_archive(url: str) -> bytes:
    parsed = urllib.parse.urlparse(url)
    if parsed.scheme != "https" or not parsed.hostname or parsed.username or parsed.password:
        _fail("The contract archive URL must be HTTPS and must not contain credentials.")
    request = urllib.request.Request(
        url,
        headers={"User-Agent": "DEAD-EARTH-PhysiologicalAudioPackMaterializer/1.0"},
        method="GET",
    )
    try:
        with urllib.request.urlopen(request, timeout=DOWNLOAD_TIMEOUT_SECONDS) as response:
            final = urllib.parse.urlparse(response.geturl())
            if final.scheme != "https" or not final.hostname:
                _fail("The archive download redirected away from HTTPS.")
            status = getattr(response, "status", 200)
            if status != 200:
                _fail(f"Source archive returned HTTP {status}.")
            declared = response.headers.get("Content-Length")
            if declared and int(declared) > MAX_ARCHIVE_BYTES:
                _fail("Source archive Content-Length exceeds 32 MiB.")
            chunks = bytearray()
            while True:
                block = response.read(1024 * 1024)
                if not block:
                    break
                chunks.extend(block)
                if len(chunks) > MAX_ARCHIVE_BYTES:
                    _fail("Downloaded archive exceeds the 32 MiB limit.")
            return bytes(chunks)
    except (OSError, TimeoutError) as exc:
        _fail(f"Could not download the canonical source archive: {exc}")


def _validate_contract(contract: dict[str, Any]) -> list[dict[str, Any]]:
    if contract.get("version") != 1 or contract.get("targetUnity") != "6000.7.1f1":
        _fail("Unexpected physiological audio pack version or Unity target.")
    if contract.get("sampleRateHz") != 48000 or contract.get("channels") != 1:
        _fail("The contract must declare mono 48 kHz source audio.")
    if contract.get("encoding") != "PCM signed 24-bit little-endian WAV":
        _fail("The contract must declare signed little-endian PCM24 WAV.")
    clips = contract.get("assets")
    if not isinstance(clips, list) or len(clips) != 16:
        _fail("The contract must contain exactly sixteen assets.")
    names = [clip.get("name") for clip in clips]
    if set(names) != EXPECTED_NAMES or len(set(names)) != 16:
        _fail("The contract's 16 unique asset names differ from the runtime whitelist.")
    if sum(clip.get("category") == "breathing" for clip in clips) != 12:
        _fail("The contract must contain exactly twelve breathing assets.")
    if sum(clip.get("category") == "heartbeat" for clip in clips) != 4:
        _fail("The contract must contain exactly four heartbeat assets.")

    seen_hashes: set[str] = set()
    for clip in clips:
        name = clip["name"]
        category = clip.get("category")
        if category not in ("breathing", "heartbeat"):
            _fail(f"Invalid category in contract for {name}.")
        if not _is_sha256(clip.get("sha256")):
            _fail(f"Invalid SHA-256 declaration for {name}.")
        if clip["sha256"] in seen_hashes:
            _fail(f"Duplicate source SHA-256 in contract for {name}.")
        seen_hashes.add(clip["sha256"])
        duration = float(clip.get("durationSeconds", 0))
        if not (0.25 <= duration <= 20.0):
            _fail(f"Duration outside expected bounds for {name}.")
        if float(clip.get("integratedLufs", 0)) >= 0:
            _fail(f"Invalid integrated loudness metadata for {name}.")
        if float(clip.get("truePeakDbtp", 0)) > -6.0:
            _fail(f"True-peak headroom must be at least 6 dB for {name}.")
        folder = "HEARTBEAT" if category == "heartbeat" else "BREATHING"
        expected_path = (
            f"Assets/Resources/Audio/DEAD-EARTH_AUDIO/PLAYER/{folder}/{name}.wav"
        )
        if clip.get("resourcePath") != expected_path or clip.get("fileName") != f"{name}.wav":
            _fail(f"Unexpected Resources destination for {name}.")
        if category == "heartbeat":
            bpm = clip.get("targetBpm")
            if not clip.get("loop") or clip.get("beatsPerLoop") != 12 or bpm not in (75, 105, 135, 165):
                _fail(f"Invalid heartbeat loop metadata for {name}.")
            if abs(duration - 720.0 / bpm) > 0.00004:
                _fail(f"Heartbeat period/duration mismatch for {name}.")
        elif clip.get("targetBpm") is not None:
            _fail(f"Breathing clip must not declare BPM metadata: {name}.")
    return clips


def _validate_source_contract(clips: list[dict[str, Any]], installer_source: str,
                              runtime_source: str) -> None:
    if "ArchiveRoot = " + '"' + ARCHIVE_ROOT + '"' not in installer_source:
        _fail("The existing Unity Editor installer archive root changed.")
    for clip in clips:
        name = clip["name"]
        folder = "HEARTBEAT" if clip["category"] == "heartbeat" else "BREATHING"
        expected = f'Load("PLAYER/{folder}", "{name}")'
        if expected not in runtime_source:
            _fail(f"NeuroBodyAudio no longer consumes the expected resource key: {expected}")
        if clip["sha256"] not in installer_source:
            _fail(f"The Unity Editor installer does not pin the expected hash for {name}.")


def _read_manifest(archive: zipfile.ZipFile,
                   index: dict[str, zipfile.ZipInfo]) -> dict[str, Any]:
    path = ARCHIVE_ROOT + "manifest.json"
    info = index.get(path)
    if info is None or info.file_size <= 2 or info.file_size > MAX_MANIFEST_BYTES:
        _fail("Embedded source manifest is missing or oversized.")
    try:
        manifest = json.loads(archive.read(info))
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        _fail(f"Embedded source manifest is invalid JSON: {exc}")
    if not isinstance(manifest, dict):
        _fail("Embedded source manifest root must be an object.")
    if manifest.get("sample_rate_hz") != 48000 or manifest.get("channels") != 1:
        _fail("Embedded source manifest must declare mono 48 kHz audio.")
    if manifest.get("format") != "WAV PCM24":
        _fail("Embedded source manifest must declare WAV PCM24.")
    entries = manifest.get("entries")
    if not isinstance(entries, list) or len(entries) != 16:
        _fail("Embedded source manifest must contain exactly 16 entries.")
    files = [entry.get("file") for entry in entries if isinstance(entry, dict)]
    if len(files) != 16 or len(set(files)) != 16:
        _fail("Embedded source manifest has duplicate or malformed entries.")
    return manifest


def _validate_wav(data: bytes, clip: dict[str, Any]) -> dict[str, Any]:
    if len(data) < 44 or len(data) > MAX_WAV_BYTES:
        _fail(f"WAV byte length outside allowed range for {clip['name']}.")
    if data[:4] != b"RIFF" or data[8:12] != b"WAVE":
        _fail(f"Invalid RIFF/WAVE header for {clip['name']}.")
    if struct.unpack_from("<I", data, 4)[0] + 8 != len(data):
        _fail(f"RIFF container length does not match byte length for {clip['name']}.")
    try:
        with wave.open(io.BytesIO(data), "rb") as wav:
            channels = wav.getnchannels()
            sample_rate = wav.getframerate()
            sample_width = wav.getsampwidth()
            frame_count = wav.getnframes()
            compression = wav.getcomptype()
            pcm = wav.readframes(frame_count)
    except (wave.Error, EOFError) as exc:
        _fail(f"Unable to parse WAV frames for {clip['name']}: {exc}")
    if channels != 1 or sample_rate != 48000 or sample_width != 3 or compression != "NONE":
        _fail(f"{clip['name']} is not mono 48 kHz PCM24.")
    if len(pcm) != frame_count * 3:
        _fail(f"PCM data length does not match frame count for {clip['name']}.")
    duration = frame_count / 48000.0
    expected_duration = float(clip["durationSeconds"])
    if abs(duration - expected_duration) > 0.00004:
        _fail(f"Installed source duration mismatch for {clip['name']}: {duration:.8f}s.")
    # Validate that the source is clean PCM and the authored fade reaches exact silence.
    first_sample = int.from_bytes(pcm[0:3], "little", signed=True)
    last_sample = int.from_bytes(pcm[-3:], "little", signed=True)
    if first_sample != 0 or last_sample != 0:
        _fail(f"{clip['name']} does not have zero-valued boundary samples for a clean fade/loop seam.")
    peak = 0
    for offset in range(0, len(pcm), 3):
        value = int.from_bytes(pcm[offset:offset + 3], "little", signed=True)
        peak = max(peak, abs(value))
    if peak >= 8388608:
        _fail(f"PCM clipping detected in {clip['name']}.")
    return {
        "sampleRateHz": sample_rate,
        "channels": channels,
        "bitsPerSample": sample_width * 8,
        "frames": frame_count,
        "durationSeconds": duration,
        "firstSample": first_sample,
        "lastSample": last_sample,
        "peakPcm24": peak,
    }



def _safe_resource_destination(project_root: Path, resource_path: str) -> Path:
    """Resolve a whitelisted Resources path without following repository symlinks."""
    if not isinstance(resource_path, str) or not resource_path or "\\" in resource_path:
        _fail("Invalid physiological Resources destination path.")
    relative = PurePosixPath(resource_path)
    if relative.is_absolute() or any(part in ("", ".", "..") for part in relative.parts):
        _fail(f"Unsafe physiological Resources destination: {resource_path!r}")

    root = Path(project_root).resolve()
    destination = root.joinpath(*relative.parts)
    current = root
    for part in relative.parts[:-1]:
        current = current / part
        if current.is_symlink():
            _fail(f"Refusing a symlinked Resources directory: {current}")
        if current.exists() and not current.is_dir():
            _fail(f"Resources destination parent is not a directory: {current}")

    if destination.is_symlink():
        _fail(f"Refusing a symlinked physiological WAV destination: {destination}")

    try:
        destination.parent.resolve().relative_to(root)
    except ValueError:
        _fail(f"Physiological WAV destination escapes the project root: {destination}")
    return destination


def materialize_archive(*, archive_bytes: bytes, project_root: Path,
                        contract: dict[str, Any], installer_source: str,
                        runtime_source: str) -> dict[str, Any]:
    """Validate all payloads first, then commit exactly the 16 missing WAVs atomically."""
    project_root = Path(project_root).resolve()
    clips = _validate_contract(contract)
    _validate_source_contract(clips, installer_source, runtime_source)

    archive = _read_archive_bytes(archive_bytes)
    try:
        index = _validate_zip_index(archive)
        manifest = _read_manifest(archive, index)
        manifest_entries = {entry["file"]: entry for entry in manifest["entries"]}
        validated: list[tuple[dict[str, Any], bytes, dict[str, Any]]] = []
        expected_archive_members = {ARCHIVE_ROOT + "manifest.json"}

        for clip in clips:
            resource = clip["resourcePath"]
            expected_archive_members.add(ARCHIVE_ROOT + resource)
            manifest_entry = manifest_entries.get(resource)
            if manifest_entry is None:
                _fail(f"Embedded archive manifest omits {resource}.")
            folder = "HEARTBEAT" if clip["category"] == "heartbeat" else "BREATHING"
            expected_entry = {
                "category": clip["category"],
                "loop": bool(clip["loop"]),
                "sha256": clip["sha256"],
                "sample_rate_hz": 48000,
                "channels": 1,
                "subtype": "PCM_24",
            }
            for key, value in expected_entry.items():
                if manifest_entry.get(key) != value:
                    _fail(f"Embedded manifest {key} mismatch for {clip['name']}.")
            if abs(float(manifest_entry.get("duration_seconds", -1)) -
                   float(clip["durationSeconds"])) > 0.00004:
                _fail(f"Embedded manifest duration mismatch for {clip['name']}.")
            bpm = clip.get("targetBpm") or 0
            beats = 12 if clip["category"] == "heartbeat" else 0
            if manifest_entry.get("target_bpm", 0) != bpm or manifest_entry.get("beats_per_loop", 0) != beats:
                _fail(f"Embedded manifest BPM/beat count mismatch for {clip['name']}.")

            archive_path = ARCHIVE_ROOT + resource
            member = index.get(archive_path)
            if member is None or member.file_size < 44 or member.file_size > MAX_WAV_BYTES:
                _fail(f"Missing or invalid source archive WAV: {archive_path}")
            payload = archive.read(member)
            digest = _sha256(payload)
            if digest != clip["sha256"]:
                _fail(f"SHA-256 mismatch for {clip['name']}: expected {clip['sha256']}, got {digest}.")
            wav_info = _validate_wav(payload, clip)
            validated.append((clip, payload, wav_info))

        # Any additional archive content is ignored only if it is benign, in-root metadata.
        for name, info in index.items():
            if info.is_dir():
                continue
            if name not in expected_archive_members:
                if not name.startswith(ARCHIVE_ROOT):
                    _fail(f"Unexpected ZIP entry outside the approved package root: {name}")
                if name.endswith((".wav", ".ogg", ".mp3", ".flac", ".aiff", ".aif")):
                    _fail(f"Unwhitelisted audio payload in source ZIP: {name}")

        pending: list[tuple[dict[str, Any], bytes, dict[str, Any]]] = []
        already_current: list[dict[str, Any]] = []
        for clip, payload, wav_info in validated:
            destination = _safe_resource_destination(project_root, clip["resourcePath"])
            ogg = destination.with_suffix(".ogg")
            if ogg.is_symlink() or ogg.exists():
                _fail(f"An OGG asset already uses this Resources key: {ogg}")
            if destination.exists():
                if not destination.is_file() or destination.is_symlink():
                    _fail(f"Destination is not a regular file: {destination}")
                if _sha256(destination.read_bytes()) != clip["sha256"]:
                    _fail(f"Refusing to overwrite unknown or artist-authored audio: {destination}")
                already_current.append(clip)
            else:
                pending.append((clip, payload, wav_info))

        # Stage and re-hash every payload before exposing any new target file.
        created: list[Path] = []
        stage_root = Path(tempfile.mkdtemp(prefix=".dead-earth-phys-audio-", dir=project_root))
        try:
            staged: list[tuple[Path, Path, dict[str, Any], dict[str, Any]]] = []
            for clip, payload, wav_info in pending:
                target = _safe_resource_destination(project_root, clip["resourcePath"])
                target.parent.mkdir(parents=True, exist_ok=True)
                target = _safe_resource_destination(project_root, clip["resourcePath"])
                stage = stage_root / (clip["name"] + ".wav")
                stage.write_bytes(payload)
                if _sha256(stage.read_bytes()) != clip["sha256"]:
                    _fail(f"Staged file hash changed for {clip['name']}.")
                staged.append((stage, target, clip, wav_info))

            for stage, target, clip, wav_info in staged:
                verified_target = _safe_resource_destination(project_root, clip["resourcePath"])
                if verified_target != target or target.exists() or target.is_symlink():
                    _fail(f"Target changed during commit; refusing overwrite: {target}")
                os.replace(stage, target)
                created.append(target)
        except Exception:
            for target in reversed(created):
                try:
                    target.unlink(missing_ok=True)
                except OSError:
                    pass
            raise
        finally:
            shutil.rmtree(stage_root, ignore_errors=True)

        return {
            "result": "PASS",
            "expected": 16,
            "installed": len(pending),
            "alreadyCurrent": len(already_current),
            "sampleRateHz": 48000,
            "channels": 1,
            "encoding": "PCM24",
            "assets": [
                {
                    "name": clip["name"],
                    "resourcePath": clip["resourcePath"],
                    "sha256": clip["sha256"],
                    "durationSeconds": wav_info["durationSeconds"],
                    "frames": wav_info["frames"],
                    "peakPcm24": wav_info["peakPcm24"],
                }
                for clip, _, wav_info in validated
            ],
            "unityMetaFiles": "NOT GENERATED — Unity Editor import remains required",
            "runtimeListeningQA": "NOT RUN — Unity Play Mode/device listening remains required",
        }
    finally:
        archive.close()


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project-root", type=Path, default=ROOT)
    parser.add_argument("--archive", type=Path,
                        help="Optional already-downloaded source archive; default downloads contract URL.")
    parser.add_argument("--report", type=Path,
                        help="Optional JSON report destination outside or inside the checkout.")
    args = parser.parse_args()
    project_root = args.project_root.resolve()
    contract_path = project_root / "Documentation/Production/DEAD_EARTH_PHYSIOLOGICAL_AUDIO_PACK_V1.json"
    installer_path = project_root / "Assets/Editor/PhysiologicalAudioPackInstaller.cs"
    runtime_path = project_root / "Assets/Scripts/Audio/NeuroBodyAudio.cs"
    contract = json.loads(contract_path.read_text(encoding="utf-8"))
    installer_source = installer_path.read_text(encoding="utf-8")
    runtime_source = runtime_path.read_text(encoding="utf-8")
    archive_bytes = args.archive.read_bytes() if args.archive else _download_archive(contract["sourceArchiveUrl"])
    result = materialize_archive(
        archive_bytes=archive_bytes,
        project_root=project_root,
        contract=contract,
        installer_source=installer_source,
        runtime_source=runtime_source,
    )
    serialized = json.dumps(result, indent=2, ensure_ascii=False) + "\n"
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(serialized, encoding="utf-8")
    print(serialized, end="")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, KeyError, TypeError, json.JSONDecodeError, ValueError, zipfile.BadZipFile) as exc:
        print(f"Physiological audio materialization FAILED: {exc}", file=sys.stderr)
        raise SystemExit(1)
