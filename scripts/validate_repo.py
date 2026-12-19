#!/usr/bin/env python3
"""License-free repository contracts and explicit Unity production-readiness gates."""
from pathlib import Path
import argparse
import json
import os
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
errors = []

def require(condition, message):
    if not condition:
        errors.append(message)

def exists(relative):
    return (ROOT / relative).is_file()

def production_blockers():
    blockers = []
    manifest = {}
    manifest_path = ROOT / "Packages/manifest.json"
    if manifest_path.is_file():
        try:
            manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        except (json.JSONDecodeError, OSError):
            pass
    dependencies = manifest.get("dependencies", {}) if isinstance(manifest, dict) else {}

    checks = [
        ("URP package dependency", "com.unity.render-pipelines.universal" in dependencies,
         "Install the URP version offered as compatible by Unity 6.7.1f1 Package Manager; do not guess a version."),
        ("resolved package lock", exists("Packages/packages-lock.json"),
         "Open the pinned project in Unity 6.7.1f1, resolve packages, and commit Packages/packages-lock.json."),
        ("Chapter 01 scene", exists("Assets/Scenes/Chapter01.unity"),
         "Create and serialize the coastal-to-forest Chapter01 scene."),
        ("Input Actions asset", any(ROOT.glob("Assets/**/*.inputactions")),
         "Create Gameplay/UI action maps and bind touch plus keyboard/gamepad to the same actions."),
        ("test assembly definitions", any(ROOT.glob("Assets/**/Tests/**/*.asmdef")) or any(ROOT.glob("Assets/**/Tests/*.asmdef")),
         "Add EditMode and PlayMode test assemblies with real Unity Test Framework tests."),
        ("serialized prefabs", any(ROOT.glob("Assets/**/*.prefab")),
         "Create and commit the player, enemy, interaction, and UI prefabs required by Chapter 01."),
        ("Unity project settings", exists("ProjectSettings/ProjectSettings.asset") and exists("ProjectSettings/EditorBuildSettings.asset"),
         "Open/save the project in the pinned Editor and commit generated project/build settings."),
        ("audio source files", any((ROOT / "Assets/Audio/Ambience/Chapter01").glob("*.mp3")) if (ROOT / "Assets/Audio/Ambience/Chapter01").exists() else False,
         "Recover and import the approved Chapter 01 ambience MP3s; metadata and scripts are not audio assets."),
    ]
    for name, ready, action in checks:
        if not ready:
            blockers.append((name, action))
    return blockers, dependencies

# Core repository contracts.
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
    missions = len(re.findall(r"new CampaignMission\\(", source))
    dialogues = len(re.findall(r"new CampaignDialogueBeat\\(", source))
    choices = len(re.findall(r"new CampaignChoice\\(", source))
    require(missions == 15, f"Expected 15 authored missions, found {missions}.")
    require(dialogues == 24, f"Expected 24 authored dialogue beats, found {dialogues}.")
    require(choices == 6, f"Expected 6 authored campaign choices, found {choices}.")

if save_path.is_file():
    save = save_path.read_text(encoding="utf-8")
    require("CurrentSchemaVersion = 2" in save, "Campaign save schema v2 contract changed; review migration before updating this gate.")

# Static source contracts only; these checks do not compile C#.
runtime_contracts = {
    "Assets/Scripts/Settings/GameSettingsService.cs": [
        "CurrentSchemaVersion = 2", "lastAppliedGraphicsPreset",
        "File.Replace(temp, SavePath, backup)", "OnApplicationPause(bool paused)",
    ],
    "Assets/Scripts/Input/MobileInputService.cs": [
        "hasApplicationFocus", "applicationPaused", "componentDisabled",
        "IsMoveZone(touch.position)", "IsLookZone(touch.position)", "ReleaseAllInputs();",
    ],
    "Assets/Scripts/Camera/OrbitCamera.cs": [
        "Current.lookSensitivity", "Current.aimSensitivityMultiplier", "Current.invertLookY",
    ],
    "Assets/Scripts/Characters/PerceptionNoiseBus.cs": [
        "public static event Action<Stimulus> Emitted", "public static void Emit",
    ],
    "Assets/Scripts/Combat/EnemyCombatBrain.cs": [
        "PerceptionNoiseBus.Emitted += OnNoiseHeard", "IsSameHierarchy(stimulus.Source, transform)",
        "lastKnownPosition = stimulus.Position", "BrainState.Investigate",
    ],
    "Assets/Scripts/Combat/WeaponController.cs": ["PerceptionNoiseBus.Emit", "weapon.NoiseRadius"],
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
        require(len(assets) >= 3, "Asset provenance manifest must track the generated material sources and BLACKTIDE candidate.")
        for asset in assets:
            require(bool(asset.get("id")) and bool(asset.get("status")), "Every tracked asset needs a stable id and explicit status.")
    except (json.JSONDecodeError, OSError) as exc:
        errors.append(f"Invalid asset provenance manifest: {exc}")

require(exists("Documentation/Production/GITHUB_COMMUNITY_RESEARCH.md"),
        "Missing GitHub community research and decision log.")

blockers, dependencies = production_blockers()
has_urp_and_lock = (
    "com.unity.render-pipelines.universal" in dependencies
    and exists("Packages/packages-lock.json")
)
has_test_asmdef = any(ROOT.glob("Assets/**/Tests/**/*.asmdef")) or any(ROOT.glob("Assets/**/Tests/*.asmdef"))
unity_tests_ready = has_urp_and_lock and has_test_asmdef
android_build_ready = unity_tests_ready and exists("Assets/Scenes/Chapter01.unity")

parser = argparse.ArgumentParser()
parser.add_argument("--strict-production", action="store_true",
                    help="Fail unless all tracked Chapter 01 production prerequisites exist.")
parser.add_argument("--github-output", help="Write Unity gate booleans to a GitHub Actions output file.")
args = parser.parse_args()

if errors:
    print("DEAD-EARTH repository validation FAILED:")
    for error in errors:
        print(f" - {error}")
    sys.exit(1)

print("DEAD-EARTH repository contracts passed (static checks only).")
print(f"Unity EditMode/PlayMode gate ready: {str(unity_tests_ready).lower()}")
print(f"Android development build gate ready: {str(android_build_ready).lower()}")
if blockers:
    print("PRODUCTION READINESS: BLOCKED")
    for name, action in blockers:
        print(f" - BLOCKER: {name}. {action}")
else:
    print("PRODUCTION READINESS: prerequisites present; Unity/device validation is still required.")

if args.github_output:
    with open(args.github_output, "a", encoding="utf-8") as output:
        output.write(f"unity_tests_ready={str(unity_tests_ready).lower()}\\n")
        output.write(f"android_build_ready={str(android_build_ready).lower()}\\n")

summary_path = os.environ.get("GITHUB_STEP_SUMMARY")
if summary_path:
    with open(summary_path, "a", encoding="utf-8") as summary:
        summary.write("## DEAD-EARTH production readiness\\n\\n")
        summary.write(f"- Unity tests prerequisites: **{'ready' if unity_tests_ready else 'blocked'}**\\n")
        summary.write(f"- Android build prerequisites: **{'ready' if android_build_ready else 'blocked'}**\\n")
        for name, action in blockers:
            summary.write(f"- [ ] **{name}:** {action}\\n")

if args.strict_production and blockers:
    print("Strict production gate failed; resolve the blockers above.")
    sys.exit(2)

print("Reminder: repository checks do not prove Unity compilation, PlayMode success, Android packaging, audio playback, or device performance.")
