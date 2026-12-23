#!/usr/bin/env python3
"""Validate the canonical audio manifest and loot authoring catalogue."""
from __future__ import annotations
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
AUDIO = ROOT / "Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json"
LOOT = ROOT / "Assets/Resources/Campaign/LootPlacementCatalog.json"
VALID_BUSES = {
    "MASTER", "DIALOGUE", "RADIO", "PLAYER_BODY", "PLAYER_FOLEY", "FOOTSTEPS",
    "WATER", "WEATHER", "NATURE", "ENEMY", "WEAPONS", "IMPACTS",
    "INTERACTION", "MACHINERY", "ECHO_TRACE", "MUSIC", "UI",
}

def require(condition: bool, message: str) -> None:
    if not condition:
        raise ValueError(message)

def load(path: Path):
    require(path.is_file(), f"Missing required file: {path.relative_to(ROOT)}")
    return json.loads(path.read_text(encoding="utf-8"))

def main() -> int:
    manifest = load(AUDIO)
    require(manifest.get("version") == 1, "Unsupported audio manifest version.")
    require(manifest.get("sampleRate") == 48000, "Audio delivery sample rate must be 48 kHz.")
    ids = set()
    pending_assets = []
    builder_path = ROOT / "Assets/Editor/DeadEarthAssetBatchBuilder.cs"
    builder_source = builder_path.read_text(encoding="utf-8") if builder_path.is_file() else ""
    generated_builders = {
        "mus_three_impulses": 'WriteMusic("Three_Impulses",false)',
        "mus_blacktide_pressure": 'WriteMusic("Blacktide_Pressure",true)',
        "et_three_impulse": 'WriteSfx("DE_ThreeImpulse_Signal",0)',
        "et_echo_trace_pulse": 'WriteSfx("DE_EchoTrace_Pulse",1)',
        "m_relay_power_on": 'WriteSfx("DE_Relay_PowerOn",2)',
        "int_evidence_seal": 'WriteSfx("DE_Evidence_Seal",3)',
        "m_quarantine_gate": 'WriteSfx("DE_Quarantine_Gate",4)',
        "et_radio_carrier_lost": 'WriteSfx("DE_Radio_CarrierLost",5)',
    }
    for entry in manifest.get("entries", []):
        key = entry.get("id", "")
        require(key and key not in ids, f"Missing or duplicate audio ID: {key}")
        ids.add(key)
        require(entry.get("bus") in VALID_BUSES, f"Invalid audio bus for {key}.")
        require(bool(entry.get("resourcesPath")), f"Missing Resources path for {key}.")
        require(entry.get("minDistance", 0) >= 0, f"Negative min distance for {key}.")
        require(entry.get("maxDistance", 0) >= entry.get("minDistance", 0),
                f"Invalid distance range for {key}.")
        audio_root = ROOT / "Assets/Resources/Audio"
        ogg = audio_root / (entry["resourcesPath"] + ".ogg")
        wav = audio_root / (entry["resourcesPath"] + ".wav")
        if ogg.is_file() or wav.is_file():
            continue
        if entry.get("generationStatus") == "pending":
            brief = entry.get("productionBrief", "")
            require(bool(brief), f"Pending audio asset has no production brief: {key}")
            brief_path = ROOT / brief
            require(brief_path.is_file(), f"Missing production brief for pending audio asset {key}: {brief}")
            pending_assets.append(key)
            continue
        generated_contract = generated_builders.get(key)
        if generated_contract:
            require(generated_contract in builder_source,
                    f"Missing Editor generation contract for deferred audio asset: {key}")
            pending_assets.append(key)
            continue
        require(False, f"Audio asset missing for {key}: expected {ogg.relative_to(ROOT)} or {wav.relative_to(ROOT)}")
    require(len(ids) >= 50, "Audio manifest unexpectedly contains too few entries.")

    loot = load(LOOT)
    require(loot.get("schemaVersion") == 1, "Unsupported loot catalogue version.")
    archetypes = {x["itemId"]: x for x in loot.get("itemArchetypes", [])}
    require(len(archetypes) == len(loot.get("itemArchetypes", [])), "Duplicate loot archetype.")
    pickup_ids = set()
    mission_ids = set()
    for mission in loot.get("missions", []):
        mission_id = mission["missionId"]
        require(mission_id not in mission_ids, f"Duplicate loot mission: {mission_id}")
        mission_ids.add(mission_id)
        for pickup in mission.get("placements", []):
            pid = pickup["pickupId"]
            require(pid not in pickup_ids, f"Duplicate stable pickup ID: {pid}")
            pickup_ids.add(pid)
            require(pickup["itemId"] in archetypes, f"Unknown item archetype: {pickup['itemId']}")
            dims = pickup.get("containerDimensionsM", [])
            require(len(dims) == 3 and all(isinstance(v, (int, float)) and v > 0 for v in dims),
                    f"Invalid container dimensions: {pid}")
            require(all(isinstance(pickup.get(k), (int, float)) for k in ("x", "z", "yaw")),
                    f"Missing placement coordinates: {pid}")
            require(bool(pickup.get("animation")), f"Missing pickup animation family: {pid}")
    require(len(mission_ids) >= 2 and len(pickup_ids) >= 6,
            "Loot catalogue is incomplete for the authored Chapter 01 layouts.")
    print(
        f"Audio manifest: {len(ids)} unique IDs; "
        f"{len(ids)-len(pending_assets)} audio files present and "
        f"{len(pending_assets)} explicitly deferred production assets pending."
    )
    print(f"Loot catalogue: {len(mission_ids)} missions, {len(pickup_ids)} stable placements, {len(archetypes)} archetypes.")
    return 0

if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (ValueError, KeyError, TypeError, json.JSONDecodeError) as exc:
        print(f"VALIDATION FAILED: {exc}", file=sys.stderr)
        raise SystemExit(1)
