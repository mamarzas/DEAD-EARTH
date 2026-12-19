#!/usr/bin/env python3
"""Fast, license-free repository invariants for DEAD-EARTH."""
from pathlib import Path
import json
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
errors = []

def require(condition, message):
    if not condition:
        errors.append(message)

version_file = ROOT / "ProjectSettings/ProjectVersion.txt"
manifest_file = ROOT / "Packages/manifest.json"
require(version_file.is_file(), "Missing ProjectSettings/ProjectVersion.txt")
require(manifest_file.is_file(), "Missing Packages/manifest.json")

if version_file.is_file():
    version = version_file.read_text(encoding="utf-8")
    require("m_EditorVersion: 6000.7.1f1" in version, "Editor must stay pinned to Unity 6.7.1f1 LTS.")

if manifest_file.is_file():
    try:
        manifest = json.loads(manifest_file.read_text(encoding="utf-8"))
        require(isinstance(manifest.get("dependencies"), dict), "Packages/manifest.json must contain a dependencies object.")
    except (json.JSONDecodeError, OSError) as exc:
        errors.append(f"Invalid package manifest: {exc}")

content_path = ROOT / "Assets/Scripts/Story/CampaignContent.cs"
director_path = ROOT / "Assets/Scripts/Story/CampaignDirector.cs"
save_path = ROOT / "Assets/Scripts/Save/AdventureSaveSystem.cs"
for path in (content_path, director_path, save_path):
    require(path.is_file(), f"Missing required runtime source: {path.relative_to(ROOT)}")

if content_path.is_file():
    source = content_path.read_text(encoding="utf-8")
    missions = len(re.findall(r"new CampaignMission\(", source))
    dialogues = len(re.findall(r"new CampaignDialogueBeat\(", source))
    choices = len(re.findall(r"new CampaignChoice\(", source))
    require(missions == 15, f"Expected 15 authored missions, found {missions}.")
    require(dialogues == 24, f"Expected 24 authored dialogue beats, found {dialogues}.")
    require(choices == 6, f"Expected 6 authored campaign choices, found {choices}.")

if save_path.is_file():
    save = save_path.read_text(encoding="utf-8")
    require("CurrentSchemaVersion = 2" in save, "Campaign save schema v2 contract changed; review migration before updating this gate.")


# Chapter 01 runtime contracts: static repository checks only (not a C# or Unity compile).
runtime_contracts = {
    "Assets/Scripts/Settings/GameSettingsService.cs": [
        "CurrentSchemaVersion = 2",
        "lastAppliedGraphicsPreset",
        "File.Replace(temp, SavePath, backup)",
        "OnApplicationPause(bool paused)",
    ],
    "Assets/Scripts/Input/MobileInputService.cs": [
        "hasApplicationFocus",
        "applicationPaused",
        "componentDisabled",
        "IsMoveZone(touch.position)",
        "IsLookZone(touch.position)",
        "ReleaseAllInputs();",
    ],
    "Assets/Scripts/Camera/OrbitCamera.cs": [
        "Current.lookSensitivity",
        "Current.aimSensitivityMultiplier",
        "Current.invertLookY",
    ],
    "Assets/Scripts/Characters/PerceptionNoiseBus.cs": [
        "public static event Action<Stimulus> Emitted",
        "public static void Emit",
    ],
    "Assets/Scripts/Combat/EnemyCombatBrain.cs": [
        "PerceptionNoiseBus.Emitted += OnNoiseHeard",
        "IsSameHierarchy(stimulus.Source, transform)",
        "lastKnownPosition = stimulus.Position",
        "BrainState.Investigate",
    ],
    "Assets/Scripts/Combat/WeaponController.cs": [
        "PerceptionNoiseBus.Emit",
        "weapon.NoiseRadius",
    ],
}
for relative, markers in runtime_contracts.items():
    path = ROOT / relative
    require(path.is_file(), f"Missing Chapter 01 runtime source: {relative}")
    if path.is_file():
        source = path.read_text(encoding="utf-8")
        for marker in markers:
            require(marker in source, f"Runtime contract marker missing in {relative}: {marker}")

asset_manifest = ROOT / "Documentation/Production/ASSET_PROVENANCE_MANIFEST.json"
require(asset_manifest.is_file(), "Missing non-hero asset provenance manifest.")
if asset_manifest.is_file():
    try:
        assets = json.loads(asset_manifest.read_text(encoding="utf-8")).get("assets", [])
        require(len(assets) >= 3, "Asset provenance manifest must track the two generated material sources and BLACKTIDE candidate.")
        for asset in assets:
            require(bool(asset.get("id")) and bool(asset.get("status")), "Every tracked asset needs a stable id and explicit status.")
    except (json.JSONDecodeError, OSError) as exc:
        errors.append(f"Invalid asset provenance manifest: {exc}")

research_doc = ROOT / "Documentation/Production/GITHUB_COMMUNITY_RESEARCH.md"
require(research_doc.is_file(), "Missing GitHub community research and decision log.")

if errors:
    print("DEAD-EARTH repository validation FAILED:")
    for error in errors:
        print(f" - {error}")
    sys.exit(1)

print("DEAD-EARTH repository validation passed.")
print("Unity project bootstrap and campaign content invariants are present.")
print("This check is not a substitute for Unity compilation, PlayMode tests, or Android device validation.")
