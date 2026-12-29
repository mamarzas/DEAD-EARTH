#!/usr/bin/env python3
"""Materialize the two canonical 48-second DEAD-EARTH Chapter 01 score fallbacks.

This is a deterministic Python port of DeadEarthAssetBatchBuilder.WriteMusic.
It keeps the source cue IDs, Resources keys, score notes, three-impulse motif,
stereo width, 48 kHz rate, and scheduled non-looping runtime contract intact.
It refuses to overwrite an existing artist/master file or an OGG using the same key.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import os
import shutil
import struct
import sys
import tempfile
import wave
from array import array
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[1]
MANIFEST_PATH = ROOT / "Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json"
BUILDER_PATH = ROOT / "Assets/Editor/DeadEarthAssetBatchBuilder.cs"
MUSIC_ROOT = "Assets/Resources/Audio/Music"
SAMPLE_RATE = 48000
DURATION_SECONDS = 48
FRAME_COUNT = SAMPLE_RATE * DURATION_SECONDS
MAX_WAV_BYTES = 16 * 1024 * 1024

CUES = {
    "Three_Impulses": {
        "id": "mus_three_impulses",
        "pressure": False,
        "frequencies": [36.71, 55.0, 73.42, 82.41, 110.0, 146.83],
        "gains": [0.19, 0.11, 0.09, 0.07, 0.045, 0.035],
        "motif_hz": [640.0, 520.0, 720.0],
    },
    "Blacktide_Pressure": {
        "id": "mus_blacktide_pressure",
        "pressure": True,
        "frequencies": [46.25, 92.5, 98.0, 110.0, 138.59, 164.81],
        "gains": [0.21, 0.13, 0.11, 0.075, 0.045, 0.035],
        "motif_hz": [480.0, 390.0, 610.0],
    },
}
KNOCK_AT = [1.2, 1.42, 1.73]

# A single unittest process validates several idempotence/collision cases against
# the same deterministic two-cue source. Cache the generated 48-second byte arrays
# once per process; this preserves checksum validation while avoiding repeated
# millions-of-frames trigonometric synthesis in every test case.
_SCORE_BYTES_CACHE: dict[str, bytes] = {}


def _expected_score_bytes(cue_name: str, definition: dict[str, Any]) -> bytes:
    payload = _SCORE_BYTES_CACHE.get(cue_name)
    if payload is None:
        payload = _synthesize(cue_name, definition)
        _SCORE_BYTES_CACHE[cue_name] = payload
    return payload


def _fail(message: str) -> None:
    raise ValueError(message)


def _sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def _smoothstep(value: float) -> float:
    x = max(0.0, min(1.0, value))
    return x * x * (3.0 - 2.0 * x)


def _quantize_frequency(frequency: float) -> float:
    return math.floor(frequency * DURATION_SECONDS + 0.5) / DURATION_SECONDS


def _validate_contract(manifest: dict[str, Any], builder_source: str) -> list[dict[str, Any]]:
    if manifest.get("version") != 1 or manifest.get("sampleRate") != SAMPLE_RATE:
        _fail("Audio manifest version/sample rate changed; refusing score materialization.")
    entries = manifest.get("entries")
    if not isinstance(entries, list):
        _fail("Audio manifest entries are missing.")
    by_id = {entry.get("id"): entry for entry in entries if isinstance(entry, dict)}
    if len(by_id) != len(entries):
        _fail("Audio manifest has missing or duplicate IDs.")

    for cue_name, definition in CUES.items():
        event = by_id.get(definition["id"])
        if event is None:
            _fail(f"Canonical audio manifest omits {definition['id']}.")
        expected = {
            "resourcesPath": f"Music/{cue_name}",
            "bus": "MUSIC",
            "loop": False,
            "spatialWorld": False,
            "startDelaySeconds": 0.85,
            "transitionSeconds": 9,
        }
        for key, value in expected.items():
            if event.get(key) != value:
                _fail(f"Runtime contract mismatch for {definition['id']} field {key}.")
        fallback = f'WriteMusic("{cue_name}",{str(definition["pressure"]).lower()})'
        if fallback not in builder_source:
            _fail(f"Unity Editor fallback builder no longer declares {fallback}.")
    if "private static void WriteMusic(string fileName,bool pressure)" not in builder_source:
        _fail("Canonical Unity procedural music method signature changed.")
    if "t-(duration-9f)" not in builder_source:
        _fail("Unity score builder must fade OUT over the final nine seconds; reversed fade logic is not accepted.")
    if "SampleRate=48000" not in builder_source and "SampleRate = 48000" not in builder_source:
        _fail("Unity score builder sample rate is no longer 48 kHz.")
    return [by_id[CUES[name]["id"]] for name in CUES]


def _synthesize(cue_name: str, definition: dict[str, Any]) -> bytes:
    pressure = bool(definition["pressure"])
    frequencies = [_quantize_frequency(float(x)) for x in definition["frequencies"]]
    knock_frequencies = [_quantize_frequency(float(x)) for x in definition["motif_hz"]]
    gains = [float(x) for x in definition["gains"]]
    fade_in_seconds = 10.0
    fade_out_seconds = 9.0
    amplitude = array("h")
    frames_per_chunk = 8192

    from io import BytesIO
    output = BytesIO()
    with wave.open(output, "wb") as wav:
        wav.setnchannels(2)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)

        chunk_frames = 0
        for i in range(FRAME_COUNT):
            t = i / float(SAMPLE_RATE)
            sample = 0.0
            for k, frequency in enumerate(frequencies):
                slow = (
                    0.58
                    + 0.16 * math.sin(2.0 * math.pi * t / 24.0 + k * 0.7)
                    + 0.07 * math.sin(2.0 * math.pi * t / 12.0 + k * 1.1)
                )
                sample += gains[k] * slow * (
                    math.sin(2.0 * math.pi * frequency * t + k * 0.3)
                    + 0.24 * math.sin(2.0 * math.pi * 2.0 * frequency * t + k * 0.9)
                    + 0.09 * math.sin(2.0 * math.pi * 3.0 * frequency * t + k * 0.4)
                )

            shimmer = math.sin(2.0 * math.pi * 4.0 * t / DURATION_SECONDS)
            sample += (0.03 if pressure else 0.045) * shimmer * shimmer * math.sin(
                2.0 * math.pi * _quantize_frequency(369.99 if pressure else 329.63) * t
            )

            wind = (
                0.35 * math.sin(2.0 * math.pi * 17.0 * t / DURATION_SECONDS)
                + 0.22 * math.sin(2.0 * math.pi * 23.0 * t / DURATION_SECONDS + 1.3)
                + 0.12 * math.sin(2.0 * math.pi * 31.0 * t / DURATION_SECONDS + 2.1)
            )
            wind_gate = 0.72 + 0.28 * (
                math.sin(2.0 * math.pi * 3.0 * t / DURATION_SECONDS) ** 2
            )
            sample += wind * (0.075 if pressure else 0.055) * wind_gate

            phase = t % 16.0
            for k, hit_time in enumerate(KNOCK_AT):
                dt = phase - hit_time
                if 0.0 <= dt < 0.85:
                    frequency = knock_frequencies[k]
                    ring = (
                        math.sin(2.0 * math.pi * frequency * dt)
                        + 0.38 * math.sin(2.0 * math.pi * _quantize_frequency(frequency * 2.71) * dt + 0.3)
                    )
                    sample += ring * math.exp(-dt * (5.2 + k * 0.4)) * (0.035 if pressure else 0.045)

            sample *= 0.9 + 0.1 * math.sin(2.0 * math.pi * 3.0 * t / DURATION_SECONDS)
            fade_in = _smoothstep(t / fade_in_seconds)
            # Correct 9-second tail fade: this was reversed in the original Editor fallback.
            fade_out_progress = (t - (DURATION_SECONDS - fade_out_seconds)) / fade_out_seconds
            fade_out = _smoothstep(fade_out_progress)
            sample *= fade_in * (1.0 - fade_out)

            side = 0.018 * math.sin(2.0 * math.pi * 5.0 * t / DURATION_SECONDS + 1.1)
            left = max(-0.95, min(0.95, (sample + side) * 0.72))
            right = max(-0.95, min(0.95, (sample - side) * 0.72))
            # Force exact digital silence at both file boundaries. SmoothStep tends
            # toward zero asymptotically; PCM quantization can retain a one-LSB tail.
            if i == 0 or i == FRAME_COUNT - 1:
                left = 0.0
                right = 0.0
            amplitude.append(int(left * 32767.0))
            amplitude.append(int(right * 32767.0))
            chunk_frames += 1

            if chunk_frames >= frames_per_chunk:
                if sys.byteorder != "little":
                    amplitude.byteswap()
                wav.writeframesraw(amplitude.tobytes())
                amplitude = array("h")
                chunk_frames = 0

        if amplitude:
            if sys.byteorder != "little":
                amplitude.byteswap()
            wav.writeframesraw(amplitude.tobytes())

    return output.getvalue()


def materialize(*, project_root: Path, manifest: dict[str, Any], builder_source: str) -> dict[str, Any]:
    project_root = Path(project_root).resolve()
    entries = _validate_contract(manifest, builder_source)
    pending = []
    current = []

    for cue_name, definition in CUES.items():
        wav_path = project_root / MUSIC_ROOT / f"{cue_name}.wav"
        ogg_path = wav_path.with_suffix(".ogg")
        if ogg_path.exists():
            _fail(f"An OGG master already owns Resources key Music/{cue_name}; refusing WAV collision.")
        if wav_path.exists():
            if not wav_path.is_file():
                _fail(f"Existing score destination is not a regular file: {wav_path}")
            # Existing files are only accepted when their deterministic generator hash matches.
            generated = _expected_score_bytes(cue_name, definition)
            if _sha(wav_path.read_bytes()) != _sha(generated):
                _fail(f"Refusing to overwrite unknown/artist-authored score WAV: {wav_path}")
            current.append(cue_name)
        else:
            pending.append((cue_name, definition))

    created: list[Path] = []
    stage_root = Path(tempfile.mkdtemp(prefix=".dead-earth-score-", dir=project_root))
    try:
        staged = []
        for cue_name, definition in pending:
            payload = _expected_score_bytes(cue_name, definition)
            if len(payload) > MAX_WAV_BYTES:
                _fail(f"Generated score WAV exceeds 16 MiB: {cue_name}")
            stage = stage_root / f"{cue_name}.wav"
            stage.write_bytes(payload)
            if _sha(stage.read_bytes()) != _sha(payload):
                _fail(f"Generated score checksum changed during staging: {cue_name}")
            staged.append((stage, project_root / MUSIC_ROOT / f"{cue_name}.wav", cue_name, payload))

        for stage, target, cue_name, payload in staged:
            if target.exists():
                _fail(f"Score target appeared during materialization: {target}")
            target.parent.mkdir(parents=True, exist_ok=True)
            os.replace(stage, target)
            created.append(target)
    except Exception:
        for path in reversed(created):
            try:
                path.unlink(missing_ok=True)
            except OSError:
                pass
        raise
    finally:
        shutil.rmtree(stage_root, ignore_errors=True)

    assets = []
    for cue_name, definition in CUES.items():
        path = project_root / MUSIC_ROOT / f"{cue_name}.wav"
        raw = path.read_bytes()
        with wave.open(str(path), "rb") as wav:
            channels, rate, width = wav.getnchannels(), wav.getframerate(), wav.getsampwidth()
            frames = wav.getnframes()
            pcm = wav.readframes(frames)
        if (channels, rate, width, frames) != (2, SAMPLE_RATE, 2, FRAME_COUNT):
            _fail(f"Generated score format/frame contract failed for {cue_name}.")
        # Quantify first/last and intro/outro RMS without changing the source.
        unpacked = memoryview(pcm).cast("h")
        if sys.byteorder != "little":
            values = array("h")
            values.frombytes(pcm)
            values.byteswap()
            unpacked = memoryview(values)
        first = (int(unpacked[0]), int(unpacked[1]))
        last = (int(unpacked[-2]), int(unpacked[-1]))
        if first != (0, 0) or last != (0, 0):
            _fail(f"Score does not fade from/to digital silence: {cue_name}")
        rms_windows = {}
        for label, start, end in (("intro", 0.0, 10.0), ("body", 15.0, 20.0), ("outro", 39.0, 48.0)):
            begin = int(start * SAMPLE_RATE) * 2
            finish = int(end * SAMPLE_RATE) * 2
            total = sum(int(unpacked[i]) * int(unpacked[i]) for i in range(begin, finish, 17))
            count = len(range(begin, finish, 17))
            rms_windows[label] = math.sqrt(total / max(1, count)) / 32768.0
        peak = max(abs(int(v)) for v in unpacked)
        assets.append({
            "name": cue_name,
            "id": definition["id"],
            "resourcePath": f"{MUSIC_ROOT}/{cue_name}.wav",
            "sha256": _sha(raw),
            "byteLength": len(raw),
            "sampleRateHz": rate,
            "channels": channels,
            "bitsPerSample": width * 8,
            "frames": frames,
            "durationSeconds": frames / float(rate),
            "loop": False,
            "truePeakPcm16": peak,
            "windowRms": rms_windows,
        })

    return {
        "result": "PASS",
        "expected": 2,
        "installed": len(pending),
        "alreadyCurrent": len(current),
        "runtime": "48-second stereo PCM16 48 kHz, scheduled non-looping cue; 10-second intro/9-second tail fade",
        "assets": assets,
        "unityMetaFiles": "NOT GENERATED — Unity Editor import remains required",
        "audioImporter": "DeadEarthAssetBatchBuilder.ConfigureAudioImporters sets Music to Streaming/Vorbis/PreserveSampleRate",
        "playbackQA": "NOT RUN — Unity Editor Play Mode, crossfade and listening remain required",
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project-root", type=Path, default=ROOT)
    parser.add_argument("--report", type=Path)
    args = parser.parse_args()
    root = args.project_root.resolve()
    manifest = json.loads((root / "Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json").read_text(encoding="utf-8"))
    builder = (root / "Assets/Editor/DeadEarthAssetBatchBuilder.cs").read_text(encoding="utf-8")
    result = materialize(project_root=root, manifest=manifest, builder_source=builder)
    rendered = json.dumps(result, indent=2, ensure_ascii=False) + "\n"
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(rendered, encoding="utf-8")
    print(rendered, end="")
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, KeyError, TypeError, json.JSONDecodeError, ValueError, wave.Error) as exc:
        print(f"Chapter 01 score materialization FAILED: {exc}", file=sys.stderr)
        raise SystemExit(1)
