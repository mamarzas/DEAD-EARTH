#!/usr/bin/env python3
"""Read-only forensic inspection of the canonical Red Bay generated SFX ZIP.

Reports SHA-256 and WAV PCM metadata for the exact six production entries, without
writing any file into Assets or changing the checkout. Use this when a source
contract hash is malformed or disagrees with the immutable source archive.
"""
from __future__ import annotations

import hashlib
import io
import json
import sys
import urllib.parse
import urllib.request
import wave
import zipfile
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parents[1]
CONTRACT = ROOT / "Documentation/Production/RED_BAY_GENERATED_SFX_PACK_V1.json"
PACKAGE_ROOT = "DEAD_EARTH_RedBay_Generated_Audio_v1_Package/"
ARCHIVE_ROOT = PACKAGE_ROOT + "SFX/Generated/"
SOURCE_RAW_ROOT = PACKAGE_ROOT + "Source_Raw/"
MAX_ARCHIVE_BYTES = 64 * 1024 * 1024
MAX_WAV_BYTES = 16 * 1024 * 1024


def fetch(url: str) -> bytes:
    parsed = urllib.parse.urlparse(url)
    if parsed.scheme != "https" or not parsed.hostname:
        raise ValueError("Only HTTPS source URLs are allowed.")
    request = urllib.request.Request(url, headers={"User-Agent": "DEAD-EARTH-RedBaySfxArchiveProbe/1.0"})
    with urllib.request.urlopen(request, timeout=120) as response:
        final = urllib.parse.urlparse(response.geturl())
        if final.scheme != "https" or response.status != 200:
            raise ValueError(f"Untrusted redirect or non-200 response: {response.geturl()}")
        data = bytearray()
        while True:
            block = response.read(1024 * 1024)
            if not block:
                break
            data.extend(block)
            if len(data) > MAX_ARCHIVE_BYTES:
                raise ValueError("Source archive exceeds 64 MiB.")
    return bytes(data)


def main() -> int:
    contract = json.loads(CONTRACT.read_text(encoding="utf-8"))
    data = fetch(contract["archiveUrl"])
    print(f"ARCHIVE_BYTES={len(data)}")
    with zipfile.ZipFile(io.BytesIO(data), "r") as archive:
        infos = {}
        for info in archive.infolist():
            name = info.filename
            normalized = PurePosixPath(name.rstrip("/"))
            if normalized.is_absolute() or any(part in ("", ".", "..") for part in normalized.parts):
                raise ValueError(f"Unsafe archive member path: {name}")
            if name in infos:
                raise ValueError(f"Duplicate ZIP member: {name}")
            infos[name] = info
        expected = set()
        for event in contract["events"]:
            name = ARCHIVE_ROOT + event["file"]
            expected.add(name)
            info = infos.get(name)
            if info is None or info.is_dir() or info.file_size > MAX_WAV_BYTES:
                raise ValueError(f"Missing or oversized expected source WAV: {name}")
            raw = archive.read(info)
            digest = hashlib.sha256(raw).hexdigest()
            with wave.open(io.BytesIO(raw), "rb") as wav:
                channel_count = wav.getnchannels()
                sample_rate = wav.getframerate()
                sample_width = wav.getsampwidth()
                frames = wav.getnframes()
                pcm = wav.readframes(frames)
                duration = frames / float(sample_rate)
                if sample_width == 2:
                    import struct
                    peak = max((abs(struct.unpack_from("<h", pcm, offset)[0])
                                for offset in range(0, len(pcm), 2)), default=0)
                    end = struct.unpack_from("<hh", pcm, len(pcm) - 4)
                else:
                    peak = None
                    end = None
            print(json.dumps({
                "id": event["id"],
                "file": event["file"],
                "expectedSha256": event["sha256"],
                "actualSha256": digest,
                "matchesContract": digest == event["sha256"],
                "byteLength": len(raw),
                "channels": channel_count,
                "sampleRateHz": sample_rate,
                "bitsPerSample": sample_width * 8,
                "frames": frames,
                "durationSeconds": duration,
                "endFrame": end,
                "peakPcm16": peak,
            }, ensure_ascii=False))
        raw_names = {SOURCE_RAW_ROOT + event["file"] for event in contract["events"]}
        found_raw = {name for name, info in infos.items()
                     if not info.is_dir() and name.startswith(SOURCE_RAW_ROOT)}
        if found_raw != raw_names:
            raise ValueError("Source_Raw reference WAV list differs from the six declared source files.")
        for name in sorted(found_raw):
            raw = archive.read(infos[name])
            print(json.dumps({
                "sourceRawReference": name,
                "sha256": hashlib.sha256(raw).hexdigest(),
                "byteLength": len(raw),
                "installedToRuntime": False,
            }))
        unexpected_audio = [
            name for name, info in infos.items()
            if not info.is_dir() and name not in expected and name not in raw_names
            and name.lower().endswith((".wav", ".ogg", ".mp3", ".flac", ".aiff", ".aif"))
        ]
        if unexpected_audio:
            raise ValueError("Unexpected additional audio payloads: " + ", ".join(unexpected_audio))
        print("READ_ONLY_INSPECTION_PASS=6 runtime WAVs verified; 6 Source_Raw references inventoried and left out of Runtime.")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, KeyError, TypeError, json.JSONDecodeError, ValueError, zipfile.BadZipFile, wave.Error) as exc:
        print(f"Red Bay source archive inspection FAILED: {exc}", file=sys.stderr)
        raise SystemExit(1)
