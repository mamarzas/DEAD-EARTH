#!/usr/bin/env python3
"""Fast, license-free repository and source-contract checks for DEAD-EARTH."""
from pathlib import Path
import json
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
errors = []


def require(condition, message):
    if not condition:
        errors.append(message)


def read_source(relative_path):
    path = ROOT / relative_path
    require(path.is_file(), f"Missing required runtime source: {relative_path}")
    if not path.is_file():
        return ""
    try:
        return path.read_text(encoding="utf-8")
    except OSError as exc:
        errors.append(f"Could not read {relative_path}: {exc}")
        return ""


version_file = ROOT / "ProjectSettings/ProjectVersion.txt"
manifest_file = ROOT / "Packages/manifest.json"
require(version_file.is_file(), "Missing ProjectSettings/ProjectVersion.txt")
require(manifest_file.is_file(), "Missing Packages/manifest.json")

if version_file.is_file():
    version = version_file.read_text(encoding="utf-8")
    require(
        "m_EditorVersion: 6000.7.1f1" in version,
        "Unity Editor must stay pinned to 6000.7.1f1; update the CI pin and compatibility review together.",
    )

if manifest_file.is_file():
    try:
        manifest = json.loads(manifest_file.read_text(encoding="utf-8"))
        require(
            isinstance(manifest.get("dependencies"), dict),
            "Packages/manifest.json must contain a dependencies object.",
        )
    except (json.JSONDecodeError, OSError) as exc:
        errors.append(f"Invalid package manifest: {exc}")

content = read_source("Assets/Scripts/Story/CampaignContent.cs")
read_source("Assets/Scripts/Story/CampaignDirector.cs")
save = read_source("Assets/Scripts/Save/AdventureSaveSystem.cs")
health = read_source("Assets/Scripts/Combat/HealthComponent.cs")
damage = read_source("Assets/Scripts/Combat/DamageInfo.cs")
settings = read_source("Assets/Scripts/Settings/GameSettings.cs")

if content:
    missions = len(re.findall(r"new CampaignMission\\(", content))
    dialogues = len(re.findall(r"new CampaignDialogueBeat\\(", content))
    choices = len(re.findall(r"new CampaignChoice\\(", content))
    require(missions == 15, f"Expected 15 authored missions, found {missions}.")
    require(dialogues == 24, f"Expected 24 authored dialogue beats, found {dialogues}.")
    require(choices == 6, f"Expected 6 authored campaign choices, found {choices}.")

if save:
    require(
        "CurrentSchemaVersion = 2" in save,
        "Campaign save schema v2 contract changed; review migration before updating this gate.",
    )

# Guard against regressions in the defensive runtime fixes. These are source
# contracts, not substitutes for compiling or exercising the C# in Unity.
if health:
    require("SanitizeMaximumHealth" in health, "HealthComponent must sanitize maximum health.")
    require("float.IsNaN" in health and "float.IsInfinity" in health,
            "HealthComponent must reject non-finite health values.")

if damage:
    require("float.IsNaN" in damage and "float.IsInfinity" in damage,
            "DamageInfo must reject non-finite damage and vector values.")

if settings:
    require("private static void Sanitize()" in settings,
            "GameSettings must sanitize loaded and saved preferences.")
    require("Saved settings were invalid" in settings,
            "GameSettings must recover safely from corrupt local preferences.")

if errors:
    print("DEAD-EARTH repository validation FAILED:")
    for error in errors:
        print(f" - {error}")
    sys.exit(1)

print("DEAD-EARTH repository validation passed.")
print("Unity bootstrap, campaign content, save schema, and defensive source contracts are present.")
print("This check is not a substitute for Unity compilation, EditMode/PlayMode tests, or Android device validation.")
