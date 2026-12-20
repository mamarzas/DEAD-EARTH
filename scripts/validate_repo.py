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
    require("GameFlowController.Instance.LoadChapter(destinationScene)" in checkpoint,
            "Cross-scene respawn must route through the single app flow controller.")
    require("SceneManager.LoadScene" not in checkpoint and "SceneManager.LoadSceneAsync" not in checkpoint,
            "Player checkpoint controller must not bypass the app flow controller for scene transitions.")
    require("RestoreControlAfterRecoveryFailure" in checkpoint,
            "Checkpoint recovery must restore player control if a cross-scene transition cannot be started.")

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
    require("OnNoiseEmitted" in enemy_ai and "BrainState.Investigate" in enemy_ai,
            "Enemy AI must investigate audible player noise.")

if weapon:
    require("CombatNoiseBus.Emit" in weapon,
            "Weapon fire must alert nearby enemies through the noise bus.")

if errors:
    print("DEAD-EARTH repository validation FAILED:")
    for error in errors:
        print(f" - {error}")
    sys.exit(1)

print("DEAD-EARTH repository validation passed.")
print("Unity bootstrap, campaign content, save schema, and defensive source contracts are present.")
print("This check is not a substitute for Unity compilation, EditMode/PlayMode tests, or Android device validation.")
