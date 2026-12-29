#!/usr/bin/env python3
"""Safely materialize the six checksum-pinned Red Bay one-shot SFX masters.

The production contract, canonical audio manifest and existing Unity Editor installer
must agree before any file is written. Unknown existing audio is never replaced.
Unity-generated .meta files, AudioImporter round-trip and audible/gameplay QA remain
separate Unity Editor acceptance gates.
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
CONTRACT_PATH = ROOT / "Documentation/Production/RED_BAY_GENERATED_SFX_PACK_V1.json"
RUNTIME_MANIFEST_PATH = ROOT / "Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json"
INSTALLER_PATH = ROOT / "Assets/Editor/RedBayGeneratedSfxInstaller.cs"
PACKAGE_ROOT = "DEAD_EARTH_RedBay_Generated_Audio_v1_Package/"
ARCHIVE_ROOT = PACKAGE_ROOT + "SFX/Generated/"
SOURCE_RAW_ROOT = PACKAGE_ROOT + "Source_Raw/"
RUNTIME_ROOT = "Assets/Resources/Audio/SFX/Generated"
MAX_ARCHIVE_BYTES = 64 * 1024 * 1024
MAX_TOTAL_UNCOMPRESSED_BYTES = 96 * 1024 * 1024
MAX_WAV_BYTES = 16 * 1024 * 1024
DOWNLOAD_TIMEOUT_SECONDS = 120
EXPECTED_EVENTS = {
    "et_echo_trace_pulse", "et_three_impulse", "et_radio_carrier_lost",
    "int_evidence_seal", "m_quarantine_gate", "m_relay_power_on",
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
    if not name or "\\" in name or name.startswith("/") or len(name) > 512:
        return False
    path = PurePosixPath(name.rstrip("/"))
    if path.is_absolute() or any(part in ("", ".", "..") for part in path.parts):
        return False
    if any(":" in part for part in path.parts):
        return False
    return True


def _validate_contract(contract: dict[str, Any]) -> list[dict[str, Any]]:
    if contract.get("pack") != "Red Bay Generated SFX Pack v1":
        _fail("Unexpected Red Bay SFX pack name/version.")
    if contract.get("project") != "DEAD-EARTH" or contract.get("chapter") != "01-RED-BAY":
        _fail("Red Bay SFX contract project/chapter mismatch.")
    if contract.get("sampleRateHz") != 48000 or contract.get("channels") != 2:
        _fail("Red Bay SFX source contract must be stereo 48 kHz.")
    if contract.get("bitsPerSample") != 16 or abs(float(contract.get("durationSeconds", 0)) - 4.000229) > 0.00004:
        _fail("Red Bay SFX source contract must be PCM16 at approximately 4.000229 seconds.")
    if contract.get("runtimeRoot") != RUNTIME_ROOT:
        _fail("Red Bay SFX runtime root differs from the canonical Unity installer.")
    events = contract.get("events")
    if not isinstance(events, list) or len(events) != 6:
        _fail("Red Bay SFX contract must contain exactly six events.")
    ids = [event.get("id") for event in events]
    if set(ids) != EXPECTED_EVENTS or len(set(ids)) != 6:
        _fail("Red Bay SFX contract event IDs differ from the six-event runtime whitelist.")
    files: set[str] = set()
    hashes: set[str] = set()
    for event in events:
        event_id = event["id"]
        file_name = event.get("file")
        if not isinstance(file_name, str) or not file_name.endswith(".wav") or "/" in file_name or "\\" in file_name:
            _fail(f"Unsafe or invalid WAV file name for {event_id}.")
        if file_name in files:
            _fail(f"Duplicate Red Bay SFX filename: {file_name}.")
        files.add(file_name)
        digest = event.get("sha256")
        if not _is_sha256(digest) or digest in hashes:
            _fail(f"Missing, invalid or duplicate source SHA-256 for {event_id}.")
        hashes.add(digest)
        resources_path = event.get("resourcesPath")
        if not isinstance(resources_path, str) or resources_path != f"SFX/Generated/{file_name[:-4]}":
            _fail(f"Resources key mismatch for {event_id}.")
        if event.get("bus") not in ("ECHO_TRACE", "INTERACTION", "MACHINERY"):
            _fail(f"Unexpected audio bus for {event_id}.")
        if float(event.get("integratedLufs", 0)) >= 0:
            _fail(f"Invalid LUFS metadata for {event_id}.")
        if float(event.get("truePeakDbfs", 0)) > 0:
            _fail(f"Invalid true-peak metadata for {event_id}.")
    return events


def _validate_runtime_manifest(events: list[dict[str, Any]],
                               runtime_manifest: dict[str, Any]) -> None:
    if runtime_manifest.get("version") != 1 or runtime_manifest.get("sampleRate") != 48000:
        _fail("Canonical audio_manifest.json version/sample rate mismatch.")
    manifest_entries = runtime_manifest.get("entries")
    if not isinstance(manifest_entries, list):
        _fail("Canonical audio manifest entries are missing.")
    by_id = {entry.get("id"): entry for entry in manifest_entries if isinstance(entry, dict)}
    if len(by_id) != len(manifest_entries):
        _fail("Canonical audio manifest contains missing or duplicate IDs.")
    for event in events:
        entry = by_id.get(event["id"])
        if entry is None:
            _fail(f"Canonical audio manifest omits {event['id']}.")
        if entry.get("resourcesPath") != event["resourcesPath"] or entry.get("bus") != event["bus"]:
            _fail(f"Canonical audio manifest Resources path or bus mismatch for {event['id']}.")
        if entry.get("loop") is not False:
            _fail(f"Red Bay cue must remain non-looping in the runtime manifest: {event['id']}.")


def _validate_installer_contract(events: list[dict[str, Any]], source: str) -> None:
    if ARCHIVE_ROOT not in source or f'"{RUNTIME_ROOT}"' not in source:
        _fail("Existing RedBayGeneratedSfxInstaller archive/root contract changed.")
    for event in events:
        event_id = event["id"]
        file_name = event["file"]
        resources_path = event["resourcesPath"]
        if event["sha256"] not in source:
            _fail(f"Unity Editor installer no longer pins contract SHA-256 for {event_id}.")
        if f'"{event_id}"' not in source or f'"{file_name}"' not in source or f'"{resources_path}"' not in source:
            _fail(f"Unity Editor installer whitelist mismatch for {event_id}.")


def _read_archive(data: bytes) -> zipfile.ZipFile:
    if not isinstance(data, bytes) or len(data) < 1024 or len(data) > MAX_ARCHIVE_BYTES:
        _fail("Red Bay SFX ZIP must be between 1 KiB and 64 MiB.")
    try:
        archive = zipfile.ZipFile(io.BytesIO(data), "r")
        bad = archive.testzip()
        if bad:
            archive.close()
            _fail(f"Red Bay SFX ZIP CRC check failed for {bad}.")
        return archive
    except zipfile.BadZipFile as exc:
        _fail(f"Red Bay SFX source is not a valid ZIP: {exc}")
    raise AssertionError("unreachable")


def _validate_zip_index(archive: zipfile.ZipFile) -> dict[str, zipfile.ZipInfo]:
    entries: dict[str, zipfile.ZipInfo] = {}
    total = 0
    for info in archive.infolist():
        if not _safe_zip_name(info.filename):
            _fail(f"Unsafe archive path: {info.filename!r}")
        if info.filename in entries:
            _fail(f"Duplicate ZIP entry: {info.filename}")
        if info.flag_bits & 0x1:
            _fail(f"Encrypted ZIP entry is not accepted: {info.filename}")
        mode = (info.external_attr >> 16) & 0xFFFF
        if stat.S_ISLNK(mode):
            _fail(f"ZIP symbolic link is not accepted: {info.filename}")
        if info.is_dir():
            entries[info.filename] = info
            continue
        total += info.file_size
        if total > MAX_TOTAL_UNCOMPRESSED_BYTES:
            _fail("Red Bay ZIP uncompressed size exceeds 96 MiB.")
        if info.file_size > MAX_WAV_BYTES:
            _fail(f"Red Bay ZIP member exceeds 16 MiB: {info.filename}")
        if info.compress_size == 0 and info.file_size > 0:
            _fail(f"Invalid compressed size for {info.filename}")
        if info.compress_size > 0 and info.file_size / info.compress_size > 1000:
            _fail(f"Suspicious ZIP compression ratio for {info.filename}")
        entries[info.filename] = info
    return entries


def _download_archive(url: str) -> bytes:
    parsed = urllib.parse.urlparse(url)
    if parsed.scheme != "https" or not parsed.hostname or parsed.username or parsed.password:
        _fail("Red Bay SFX archive URL must be HTTPS and contain no embedded credentials.")
    request = urllib.request.Request(
        url,
        headers={"User-Agent": "DEAD-EARTH-RedBaySfxMaterializer/1.0"},
        method="GET",
    )
    try:
        with urllib.request.urlopen(request, timeout=DOWNLOAD_TIMEOUT_SECONDS) as response:
            final = urllib.parse.urlparse(response.geturl())
            if final.scheme != "https" or not final.hostname:
                _fail("Red Bay SFX archive redirected away from HTTPS.")
            if getattr(response, "status", 200) != 200:
                _fail(f"Red Bay SFX archive returned HTTP {response.status}.")
            declared = response.headers.get("Content-Length")
            if declared and int(declared) > MAX_ARCHIVE_BYTES:
                _fail("Red Bay SFX archive Content-Length exceeds 64 MiB.")
            payload = bytearray()
            while True:
                block = response.read(1024 * 1024)
                if not block:
                    break
                payload.extend(block)
                if len(payload) > MAX_ARCHIVE_BYTES:
                    _fail("Downloaded Red Bay SFX ZIP exceeds 64 MiB.")
            return bytes(payload)
    except (OSError, TimeoutError) as exc:
        _fail(f"Unable to download Red Bay SFX archive: {exc}")


def _validate_wav(data: bytes, event: dict[str, Any]) -> dict[str, Any]:
    file_name = event["file"]
    if len(data) < 44 or len(data) > MAX_WAV_BYTES:
        _fail(f"WAV byte length outside allowed range for {file_name}.")
    if data[:4] != b"RIFF" or data[8:12] != b"WAVE":
        _fail(f"Invalid RIFF/WAVE container for {file_name}.")
    if struct.unpack_from("<I", data, 4)[0] + 8 != len(data):
        _fail(f"RIFF length mismatch for {file_name}.")
    try:
        with wave.open(io.BytesIO(data), "rb") as wav:
            channels = wav.getnchannels()
            sample_rate = wav.getframerate()
            width = wav.getsampwidth()
            frame_count = wav.getnframes()
            compression = wav.getcomptype()
            pcm = wav.readframes(frame_count)
    except (wave.Error, EOFError) as exc:
        _fail(f"Cannot decode WAV {file_name}: {exc}")
    if channels != 2 or sample_rate != 48000 or width != 2 or compression != "NONE":
        _fail(f"{file_name} is not stereo PCM16 at 48 kHz.")
    if len(pcm) != frame_count * channels * width:
        _fail(f"PCM byte count/frame count mismatch for {file_name}.")
    duration = frame_count / sample_rate
    expected = 4.000229
    if abs(duration - expected) > 0.00004:
        _fail(f"{file_name} duration {duration:.8f}s differs from 4.000229s.")
    last_left, last_right = struct.unpack_from("<hh", pcm, len(pcm) - 4)
    if last_left != 0 or last_right != 0:
        _fail(f"{file_name} does not terminate at digital silence after its authored fade.")
    peak = 0
    for offset in range(0, len(pcm), 2):
        peak = max(peak, abs(struct.unpack_from("<h", pcm, offset)[0]))
    if peak >= 32768:
        _fail(f"PCM clipping detected in {file_name}.")
    return {
        "sampleRateHz": sample_rate,
        "channels": channels,
        "bitsPerSample": width * 8,
        "frames": frame_count,
        "durationSeconds": duration,
        "lastFrame": [last_left, last_right],
        "peakPcm16": peak,
    }


def materialize_archive(*, archive_bytes: bytes, project_root: Path,
                        contract: dict[str, Any], runtime_manifest: dict[str, Any],
                        installer_source: str) -> dict[str, Any]:
    """Validate all six SFX first, then atomically create only missing whitelist files."""
    project_root = Path(project_root).resolve()
    events = _validate_contract(contract)
    _validate_runtime_manifest(events, runtime_manifest)
    _validate_installer_contract(events, installer_source)

    archive = _read_archive(archive_bytes)
    try:
        index = _validate_zip_index(archive)
        validated = []
        expected_names = {ARCHIVE_ROOT + event["file"] for event in events}
        for event in events:
            archive_name = ARCHIVE_ROOT + event["file"]
            info = index.get(archive_name)
            if info is None or info.is_dir() or info.file_size < 44 or info.file_size > MAX_WAV_BYTES:
                _fail(f"Missing or invalid whitelisted ZIP member: {archive_name}")
            payload = archive.read(info)
            digest = _sha256(payload)
            if digest != event["sha256"]:
                _fail(f"SHA-256 mismatch for {event['id']}: expected {event['sha256']}, got {digest}.")
            wav_info = _validate_wav(payload, event)
            validated.append((event, payload, wav_info))

        # The source package also carries six archival Source_Raw masters. They are
        # provenance/reference material only; runtime consumes only the six files
        # beneath SFX/Generated. Never install or rewrite Source_Raw entries.
        expected_raw_names = {SOURCE_RAW_ROOT + event["file"] for event in events}
        found_raw_names = {
            name for name, info in index.items()
            if not info.is_dir() and name.startswith(SOURCE_RAW_ROOT)
        }
        if found_raw_names != expected_raw_names:
            _fail("Source_Raw archive members differ from the six declared reference WAVs.")
        for name, info in index.items():
            if info.is_dir() or name in expected_names or name in expected_raw_names:
                continue
            if not name.startswith(PACKAGE_ROOT):
                _fail(f"Unexpected ZIP member outside the Red Bay package root: {name}")
            if name.lower().endswith((".wav", ".ogg", ".mp3", ".flac", ".aiff", ".aif")):
                _fail(f"Unwhitelisted audio payload in Red Bay source ZIP: {name}")

        pending = []
        already_current = []
        for event, payload, wav_info in validated:
            target = project_root / "Assets/Resources/Audio" / (event["resourcesPath"] + ".wav")
            ogg = target.with_suffix(".ogg")
            if ogg.exists():
                _fail(f"An OGG asset already occupies the same Resources key: {ogg}")
            if target.exists():
                if not target.is_file() or _sha256(target.read_bytes()) != event["sha256"]:
                    _fail(f"Refusing to overwrite unknown or artist-authored WAV: {target}")
                already_current.append(event)
            else:
                pending.append((event, payload, wav_info, target))

        created: list[Path] = []
        stage_root = Path(tempfile.mkdtemp(prefix=".dead-earth-redbay-sfx-", dir=project_root))
        try:
            staged = []
            for event, payload, wav_info, target in pending:
                target.parent.mkdir(parents=True, exist_ok=True)
                stage = stage_root / event["file"]
                stage.write_bytes(payload)
                if _sha256(stage.read_bytes()) != event["sha256"]:
                    _fail(f"Staged WAV checksum changed for {event['id']}.")
                staged.append((stage, target, event, wav_info))

            for stage, target, event, wav_info in staged:
                if target.exists():
                    _fail(f"Destination appeared during import; refusing overwrite: {target}")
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
            "expected": 6,
            "installed": len(pending),
            "alreadyCurrent": len(already_current),
            "sampleRateHz": 48000,
            "channels": 2,
            "encoding": "PCM16",
            "sourceRaw": [
                {
                    "file": event["file"],
                    "archivePath": SOURCE_RAW_ROOT + event["file"],
                    "sha256": _sha256(archive.read(index[SOURCE_RAW_ROOT + event["file"]])),
                    "byteLength": index[SOURCE_RAW_ROOT + event["file"]].file_size,
                    "installedToRuntime": False,
                }
                for event in events
            ],
            "assets": [
                {
                    "id": event["id"],
                    "file": event["file"],
                    "resourcesPath": event["resourcesPath"],
                    "bus": event["bus"],
                    "sha256": event["sha256"],
                    "durationSeconds": wav_info["durationSeconds"],
                    "frames": wav_info["frames"],
                    "peakPcm16": wav_info["peakPcm16"],
                    "integratedLufsMetadata": event["integratedLufs"],
                    "truePeakDbfsMetadata": event["truePeakDbfs"],
                }
                for event, _, wav_info in validated
            ],
            "unityMetaFiles": "NOT GENERATED — Unity Editor import remains required",
            "runtimeListeningQA": "NOT RUN — Play Mode and device listening remain required",
        }
    finally:
        archive.close()


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project-root", type=Path, default=ROOT)
    parser.add_argument("--archive", type=Path,
                        help="Optional source ZIP already downloaded; default uses canonical contract URL.")
    parser.add_argument("--report", type=Path)
    args = parser.parse_args()
    root = args.project_root.resolve()
    contract = json.loads((root / "Documentation/Production/RED_BAY_GENERATED_SFX_PACK_V1.json").read_text(encoding="utf-8"))
    runtime_manifest = json.loads((root / "Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json").read_text(encoding="utf-8"))
    installer_source = (root / "Assets/Editor/RedBayGeneratedSfxInstaller.cs").read_text(encoding="utf-8")
    archive_bytes = args.archive.read_bytes() if args.archive else _download_archive(contract["archiveUrl"])
    result = materialize_archive(
        archive_bytes=archive_bytes,
        project_root=root,
        contract=contract,
        runtime_manifest=runtime_manifest,
        installer_source=installer_source,
    )
    rendered = json.dumps(result, indent=2, ensure_ascii=False) + "\n"
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(rendered, encoding="utf-8")
    print(rendered, end="")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, KeyError, TypeError, json.JSONDecodeError, ValueError, zipfile.BadZipFile) as exc:
        print(f"Red Bay SFX materialization FAILED: {exc}", file=sys.stderr)
        raise SystemExit(1)
