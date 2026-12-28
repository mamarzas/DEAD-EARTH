#!/usr/bin/env python3
"""Static contract and optional installed-payload validator for physiological audio."""
from __future__ import annotations
import argparse
import hashlib
import json
import re
import sys
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CONTRACT = ROOT / "Documentation/Production/DEAD_EARTH_PHYSIOLOGICAL_AUDIO_PACK_V1.json"
INSTALLER = ROOT / "Assets/Editor/PhysiologicalAudioPackInstaller.cs"
RUNTIME_SCRIPT = ROOT / "Assets/Scripts/Audio/NeuroBodyAudio.cs"

EXPECTED = {
    "BR_Calm_Nasal_Loop", "BR_PostRun_Loop", "BR_Aiming_Loop", "BR_Stealth_Loop",
    "BR_Combat_Panting_Loop", "BR_ChestWound_Loop", "BR_EnvPressure_Loop",
    "BR_DeepBreath", "BR_SuddenGasp", "BR_WaterExit_Gasp", "BR_Cough_Short",
    "BR_LiftHeavy_Exhale", "HB_Resting_60_90BPM_Loop", "HB_Active_90_120BPM_Loop",
    "HB_HighStress_120_150BPM_Loop", "HB_Critical_150_180BPM_Loop",
}

def fail(message: str) -> None:
    raise ValueError(message)

def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project-root", type=Path, default=ROOT,
                        help="Unity project root; checks installed runtime WAVs when present.")
    args = parser.parse_args()
    project_root = args.project_root.resolve()

    contract = json.loads(CONTRACT.read_text(encoding="utf-8"))
    clips = contract.get("assets", [])
    names = [clip.get("name") for clip in clips]
    if contract.get("version") != 1 or contract.get("sampleRateHz") != 48000:
        fail("Contract version/sample-rate mismatch.")
    if contract.get("channels") != 1 or contract.get("encoding") != "PCM signed 24-bit little-endian WAV":
        fail("Contract must specify mono PCM24 WAV.")
    if len(clips) != 16 or set(names) != EXPECTED or len(set(names)) != len(names):
        fail("Expected exactly sixteen unique NeuroBodyAudio clips.")
    if sum(1 for x in clips if x["category"] == "breathing") != 12:
        fail("Expected twelve breathing assets.")
    if sum(1 for x in clips if x["category"] == "heartbeat") != 4:
        fail("Expected four heartbeat assets.")

    source = RUNTIME_SCRIPT.read_text(encoding="utf-8")
    installer = INSTALLER.read_text(encoding="utf-8")
    # Parse each actual C# ClipSpec instead of merely searching for the digest
    # somewhere in the installer. This catches truncated, swapped or stale pins.
    spec_pattern = (
        r'new ClipSpec\\("([^\"]+)",\\s*"([^\"]+)",\\s*"([^\"]+)",'
        r'\\s*(true|false),\\s*"([0-9a-f]+)",\\s*([0-9.]+)f(?:,\\s*(\\d+))?\\)'
    )
    specs = re.findall(spec_pattern, installer, re.S)
    if len(specs) != 16:
        fail(f"Expected exactly sixteen installer ClipSpecs; found {len(specs)}.")
    installer_specs = {item[0]: item[1:] for item in specs}
    if len(installer_specs) != 16:
        fail("Physiological installer contains duplicate ClipSpec names.")

    seen_hashes = set()
    present = 0
    missing = []

    for clip in clips:
        name = clip["name"]
        category = clip["category"]
        folder = "HEARTBEAT" if category == "heartbeat" else "BREATHING"
        resource_path = f"Assets/Resources/Audio/DEAD-EARTH_AUDIO/PLAYER/{folder}/{name}.wav"
        if clip["resourcePath"] != resource_path or clip["fileName"] != name + ".wav":
            fail(f"Unexpected Resources path for {name}.")

        digest = clip["sha256"]
        if len(digest) != 64 or any(ch not in "0123456789abcdef" for ch in digest):
            fail(f"Invalid SHA-256 declaration for {name}.")
        if digest in seen_hashes:
            fail(f"Duplicate source SHA-256 detected for {name}.")
        seen_hashes.add(digest)

        installer_spec = installer_specs.get(name)
        if installer_spec is None:
            fail(f"Unity installer is missing a ClipSpec for {name}.")
        folder, installer_category, installer_loop, installer_digest, duration, installer_bpm = installer_spec
        expected_folder = "HEARTBEAT" if clip["category"] == "heartbeat" else "BREATHING"
        if folder != expected_folder or installer_category != clip["category"]:
            fail(f"Unity installer folder/category contract mismatch for {name}.")
        if installer_loop != str(bool(clip["loop"])).lower():
            fail(f"Unity installer loop contract mismatch for {name}.")
        if installer_digest != digest or len(installer_digest) != 64:
            fail(f"Unity installer SHA-256 does not exactly match the manifest for {name}.")
        if abs(float(duration) - float(clip["durationSeconds"])) > 0.00004:
            fail(f"Unity installer duration does not match the manifest for {name}.")
        expected_bpm = clip.get("targetBpm")
        if (int(installer_bpm) if installer_bpm else None) != expected_bpm:
            fail(f"Unity installer BPM metadata does not match the manifest for {name}.")

        bpm = clip.get("targetBpm")
        if category == "heartbeat":
            if not clip.get("loop") or clip.get("beatsPerLoop") != 12 or bpm not in (75, 105, 135, 165):
                fail(f"Invalid heartbeat loop metadata for {name}.")
            if abs(float(clip["durationSeconds"]) - 720.0 / bpm) > 0.00004:
                fail(f"Heartbeat duration/BPM relationship is invalid for {name}.")
        elif bpm is not None:
            fail(f"Breathing clip must not declare target BPM: {name}.")

        if float(clip["integratedLufs"]) >= 0 or float(clip["truePeakDbtp"]) > -6.0:
            fail(f"Unsafe loudness/true-peak metadata for {name}.")

        wav_path = project_root / resource_path
        ogg_path = wav_path.with_suffix(".ogg")
        if ogg_path.exists():
            fail(f"Ambiguous OGG/WAV Resources key already exists for {name}.")
        if not wav_path.is_file():
            missing.append(name)
        else:
            present += 1
            if hashlib.sha256(wav_path.read_bytes()).hexdigest() != digest:
                fail(f"Installed checksum mismatch for {name}.")
            with wave.open(str(wav_path), "rb") as wav:
                if wav.getnchannels() != 1 or wav.getframerate() != 48000 or wav.getsampwidth() != 3:
                    fail(f"Installed WAV is not mono 48 kHz PCM24: {name}.")
                if abs(wav.getnframes() / 48000.0 - float(clip["durationSeconds"])) > 0.00004:
                    fail(f"Installed duration mismatch for {name}.")
            with wav_path.open("rb") as stream:
                header = stream.read(12)
            if len(header) != 12 or header[:4] != b"RIFF" or header[8:12] != b"WAVE":
                fail(f"Installed WAV RIFF header invalid: {name}.")

        load_key = f'Load("PLAYER/{folder}", "{name}")'
        if load_key not in source:
            fail(f"NeuroBodyAudio does not load {name} from its declared folder.")

    if present not in (0, 16):
        fail(f"Partial physiological audio installation detected: {present}/16 files.")
    if present == 0:
        print("Physiological audio contract: PASS — 16 pinned assets, runtime key map, PCM24/48k metadata and checksums declared.")
        print("Runtime payload: NOT INSTALLED — run the Unity Editor installer before Play Mode audio validation.")
    else:
        print("Physiological audio contract: PASS — 16/16 installed WAVs match SHA-256, PCM24 mono 48 kHz and durations.")
    print(f"Breathing: 12 | Heartbeat: 4 | Runtime payload present: {present}/16")
    return 0

if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (OSError, ValueError, KeyError, TypeError, json.JSONDecodeError, wave.Error) as exc:
        print(f"Physiological audio validation FAILED: {exc}", file=sys.stderr)
        raise SystemExit(1)
