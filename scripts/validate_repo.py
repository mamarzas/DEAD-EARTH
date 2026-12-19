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
    require("m_EditorVersion: 6000.7.0f1" in version, "Editor must stay pinned to Unity 6.7.0f1 LTS.")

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
    missions = len(re.findall(r"new CampaignMission\\(", source))
    dialogues = len(re.findall(r"new CampaignDialogueBeat\\(", source))
    choices = len(re.findall(r"new CampaignChoice\\(", source))
    require(missions == 15, f"Expected 15 authored missions, found {missions}.")
    require(dialogues == 24, f"Expected 24 authored dialogue beats, found {dialogues}.")
    require(choices == 6, f"Expected 6 authored campaign choices, found {choices}.")

if save_path.is_file():
    save = save_path.read_text(encoding="utf-8")
    require("CurrentSchemaVersion = 2" in save, "Campaign save schema v2 contract changed; review migration before updating this gate.")

if errors:
    print("DEAD-EARTH repository validation FAILED:")
    for error in errors:
        print(f" - {error}")
    sys.exit(1)

print("DEAD-EARTH repository validation passed.")
print("Unity project bootstrap and campaign content invariants are present.")
print("This check is not a substitute for Unity compilation, PlayMode tests, or Android device validation.")
