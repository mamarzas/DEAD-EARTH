#!/usr/bin/env python3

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


def exists(relative_path):
    return (ROOT / relative_path).is_file()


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


def production_blockers():
    try:
        package_manifest = json.loads(manifest_file.read_text(encoding="utf-8"))
        dependencies = package_manifest.get("dependencies", {})
    except (OSError, json.JSONDecodeError):
        dependencies = {}
    blockers = []
    if not exists("Packages/packages-lock.json"):
        blockers.append("Unity Package Manager lockfile is missing.")
    if not any(ROOT.glob("Assets/**/Tests/**/*.asmdef")) and not any(ROOT.glob("Assets/**/Tests/*.asmdef")):
        blockers.append("Unity test assemblies are missing.")
    if not exists("Assets/Scenes/Chapter01.unity"):
        blockers.append("Chapter 01 scene is missing.")
    return blockers, dependencies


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
movement = read_source("Assets/Scripts/Player/ThirdPersonExplorer.cs")
checkpoint = read_source("Assets/Scripts/Save/PlayerCheckpointController.cs")
checkpoint_interaction = read_source("Assets/Scripts/Save/CheckpointInteractable.cs")
campaign = read_source("Assets/Scripts/Story/CampaignDirector.cs")
noise_bus = read_source("Assets/Scripts/Combat/CombatNoiseBus.cs")
enemy_ai = read_source("Assets/Scripts/Combat/EnemyCombatBrain.cs")
weapon = read_source("Assets/Scripts/Combat/WeaponController.cs")
game_flow = read_source("Assets/Scripts/App/GameFlowController.cs")

if content:
    missions = len(re.findall(r"new CampaignMission\(", content))
    dialogues = len(re.findall(r"new CampaignDialogueBeat\(", content))
    choices = len(re.findall(r"new CampaignChoice\(", content))
    require(missions == 15, f"Expected 15 authored missions, found {missions}.")
    require(dialogues == 24, f"Expected 24 authored dialogue beats, found {dialogues}.")
    require(choices == 6, f"Expected 6 authored campaign choices, found {choices}.")

if save:
    require(
        "CurrentSchemaVersion = 2" in save,
        "Campaign save schema v2 contract changed; review migration before updating this gate.",
    )
    require("hasPlayerPosition" in save and "checkpointId" in save and
            "checkpointPosition" in save and "checkpointScene" in save and "hasCheckpoint" in save,
            "Save data must preserve resume position and independent checkpoint snapshots.")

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
    require("public sealed class LegacyGameSettingsData" in settings and
            "public sealed class GameSettingsData" not in settings,
            "Legacy settings DTO must not collide with GameSettingsService.GameSettingsData.")

if movement:
    require("jumpBufferRemaining" in movement and "coyoteTimeRemaining" in movement,
            "Player movement must buffer jumps and support a short coyote-time window.")
    require("public void ResetMotion()" in movement,
            "Player movement must expose a deterministic reset for checkpoint respawn.")
    require("CombatNoiseBus.Emit" in movement,
            "Walking and sprinting must emit local sound stimuli for stealth AI.")

if checkpoint:
    require("HealthComponent" in checkpoint and "RespawnRoutine" in checkpoint,
            "Player checkpoint controller must restore health and recover after death.")
    require("CaptureCurrentPosition" in checkpoint,
            "Player checkpoint controller must save position on app background/quit.")
    require("Instance.LoadChapter(destinationScene)" in checkpoint,
            "Cross-scene respawn must route through the single app flow controller.")
    require("SceneManager.LoadScene" not in checkpoint and "SceneManager.LoadSceneAsync" not in checkpoint,
            "Player checkpoint controller must not bypass the app flow controller for scene transitions.")
    require("destination = spawn;" in checkpoint and "movement.enabled = true;" in checkpoint,
            "Checkpoint recovery must use a safe local spawn and restore player controls when a cross-scene transition is unavailable.")

if checkpoint_interaction:
    require("IInteractable" in checkpoint_interaction and "checkpointId" in checkpoint_interaction,
            "Checkpoint interaction must use a stable ID and the common interaction contract.")

if campaign:
    require("bool changingMission" in campaign,
            "Re-entering the current mission must preserve completed objectives.")
    require("IsChoiceAvailable(choiceId)" in campaign,
            "Campaign choices must be restricted to their authored mission.")
    require("GameFlowController.Instance.LoadChapter(nextScene)" in campaign,
            "Chapter scene transitions must go through the app flow controller.")
    require("if (changingScene && GameFlowController.Instance == null)" in campaign,
            "Campaign progress must not mutate when a required cross-scene flow owner is missing.")

if game_flow:
    require("SceneManager.LoadSceneAsync" in game_flow,
            "GameFlowController must remain the sole high-level scene transition owner.")

if noise_bus:
    require("NoiseEmitted" in noise_bus and "audibleRadius" in noise_bus,
            "Combat noise bus must publish validated local sound stimuli.")

if enemy_ai:
    require("OnNoiseHeard" in enemy_ai and "BrainState.Investigate" in enemy_ai,
            "Enemy AI must investigate audible player noise.")

if weapon:
    require("CombatNoiseBus.Emit" in weapon,
            "Weapon fire must alert nearby enemies through the noise bus.")

# Static source contracts only; these checks do not compile C#.
runtime_contracts = {
    "Assets/Scripts/Settings/GameSettingsService.cs": [
        "CurrentSchemaVersion = 2", "lastAppliedGraphicsPreset",
        "File.Replace(temp, SavePath, backup)", "OnApplicationPause(bool paused)",
    ],
    "Assets/Scripts/Input/MobileInputService.cs": [
        "hasApplicationFocus", "applicationPaused", "componentDisabled",
        "IsMoveZone(touch.position)", "IsLookZone(touch.position)", "ResetInputs();",
    ],
    "Assets/Scripts/Camera/OrbitCamera.cs": [
        "GameSettings.Current", "LegacyGameSettingsData settings = GameSettings.Current",
        "settings.lookSensitivity", "settings.adsSensitivity",
        "settings.invertLookY", "settings.smoothing",
    ],
    "Assets/Scripts/Characters/PerceptionNoiseBus.cs": [
        "public static event Action<Stimulus> Emitted", "public static void Emit",
    ],
    "Assets/Scripts/Combat/EnemyCombatBrain.cs": [
        "PerceptionNoiseBus.Emitted += OnNoiseHeard", "source.IsChildOf(transform)",
        "lastKnownPosition = position", "BrainState.Investigate", "public float Pan =>",
    ],
    "Assets/Scripts/Combat/WeaponController.cs": [
        "PerceptionNoiseBus.Emit", "weapon.NoiseRadius",
        "public void BlockUntil", "public void BindVisuals",
    ],
    "Assets/Scripts/Player/ThirdPersonExplorer.cs": [
        "public float GroundSpeed", "public float Stride",
        "public event System.Action Jumped", "public event System.Action Landed",
        "Jumped?.Invoke()", "if (!wasGrounded && controller.isGrounded) Landed?.Invoke()",
    ],
    "Assets/Scripts/World/FieldData.cs": [
        "warnedMissingBanks", "Debug.LogWarning", "clip=Load(\"SFX/\"+fallback)",
    ],
    "Assets/Scripts/UI/FieldUI.cs": ["private static string IconGlyph", "if (!image)", "if (!img.texture)"],
    "Assets/Scripts/Online/Availability.cs": [
        "namespace DeadEarth.Online", "public const string Entry",
        "public const string Status", "public const string Detail",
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
        require(len(assets) >= 3, "Asset provenance manifest must track the generated material sources and BLACKTIDE candidate.")
        for asset in assets:
            require(bool(asset.get("id")) and bool(asset.get("status")), "Every tracked asset needs a stable id and explicit status.")
    except (json.JSONDecodeError, OSError) as exc:
        errors.append(f"Invalid asset provenance manifest: {exc}")

require(exists("Documentation/Production/GITHUB_COMMUNITY_RESEARCH.md"),
        "Missing GitHub community research and decision log.")
require(not exists(".github/workflows/archive-audit-report.ym1"),
        "GitHub Actions workflow has an invalid .ym1 extension; use .yml or .yaml.")

campaign_art_manifest = ROOT / "Documentation/Production/CAMPAIGN_ART_MANIFEST.json"
require(campaign_art_manifest.is_file(), "Missing campaign art provenance manifest.")
if campaign_art_manifest.is_file():
    try:
        campaign_art = json.loads(campaign_art_manifest.read_text(encoding="utf-8")).get("assets", [])
        require(len(campaign_art) == 9, f"Expected 9 integrated campaign images, found {len(campaign_art)}.")
        for asset in campaign_art:
            relative = asset.get("runtime_file", "")
            unity_image = ROOT / "Assets/Resources/Art/Campaign" / relative
            web_image = ROOT / "FieldPlayer/public/game/Art/Campaign" / relative
            require(bool(relative) and unity_image.is_file() and web_image.is_file(),
                    f"Campaign image is missing from Unity or FieldPlayer: {relative}")
            if unity_image.is_file() and web_image.is_file():
                require(unity_image.read_bytes() == web_image.read_bytes(),
                        f"Unity and FieldPlayer campaign art differ: {relative}")
    except (json.JSONDecodeError, OSError) as exc:
        errors.append(f"Invalid campaign art manifest: {exc}")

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

if args.strict_production and blockers:
    errors.extend(f"Production gate: {item}" for item in blockers)

if errors:
    print("DEAD-EARTH repository validation FAILED:")
    for error in errors:
        print(f" - {error}")
    sys.exit(1)

if args.github_output:
    output = Path(args.github_output)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(
        f"unity_tests_ready={str(unity_tests_ready).lower()}\n"
        f"android_build_ready={str(android_build_ready).lower()}\n"
        f"production_blockers={len(blockers)}\n",
        encoding="utf-8",
    )

print("DEAD-EARTH repository validation passed.")
print(f"Campaign image assets verified: {len(campaign_art) if campaign_art_manifest.is_file() else 0}.")
if blockers:
    print("Unity production gates still open:")
    for item in blockers:
        print(f" - {item}")
print("This check does not substitute for Unity compilation, EditMode/PlayMode tests, or Android device validation.")


