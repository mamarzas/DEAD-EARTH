#!/usr/bin/env python3
"""Static repository checks for the canonical DEAD-EARTH Unity project.

This validator deliberately does not claim to compile C# or run Unity tests.
It reports source invariants separately from Editor/package/device readiness.
"""
from pathlib import Path
import argparse
import json
import re
import struct
import sys

ROOT = Path(__file__).resolve().parents[1]


def read_text(relative):
    path = ROOT / relative
    if not path.is_file():
        return ""
    try:
        return path.read_text(encoding="utf-8")
    except (OSError, UnicodeError) as exc:
        print(f"WARNING: could not read {relative}: {exc}")
        return ""


def exists(relative):
    return (ROOT / relative).exists()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--strict-production", action="store_true",
                        help="Fail unless Unity package, settings, test and scene prerequisites are present.")
    parser.add_argument("--github-output",
                        help="Write readiness booleans to a GitHub Actions output file.")
    args = parser.parse_args()

    errors = []
    warnings = []

    def require(condition, message):
        if not condition:
            errors.append(message)

    try:
        from audit_character_expansion import validate_catalog
        expansion_catalog = json.loads(read_text("Assets/Resources/CharacterArchetypes/Expansion20.json"))
        for issue in validate_catalog(expansion_catalog):
            errors.append("Character expansion: " + issue)
    except (ImportError, json.JSONDecodeError, TypeError) as exc:
        errors.append(f"Character expansion static audit could not run: {exc}")

    require("CanStand()" in read_text("Assets/Scripts/Characters/FieldActor.cs") and
            "SetForcedCrouch" in read_text("Assets/Scripts/Input/MobileInputService.cs") and
            "CrouchCannotStandUnderLowCeiling" in read_text("Assets/Tests/PlayMode/LandingIntegration.cs"),
            "Crouch must perform ceiling clearance checks and have a PlayMode regression test.")

    require("HapticPulse()" in read_text("Assets/Scripts/Input/MobileInputService.cs") and
            "CurrentJoystickScale()" in read_text("Assets/Scripts/Input/MobileInputService.cs"),
            "Joystick scale and opt-in mobile haptics must be connected to runtime input.")
    require("AddShake(float strength)" in read_text("Assets/Scripts/Camera/OrbitCamera.cs") and
            "ApplyDifficulty()" in read_text("Assets/Scripts/Combat/EnemyCombatBrain.cs"),
            "Camera motion settings and difficulty must affect gameplay systems.")

    require("difficultyBaselineCaptured" in read_text("Assets/Scripts/Combat/EnemyCombatBrain.cs") and
            "Changed += OnSettingsChanged" in read_text("Assets/Scripts/Combat/EnemyCombatBrain.cs"),
            "Difficulty changes must update already-spawned enemy behavior without compounding modifiers.")
    require("Mathf.Clamp(GameSettings.Current.uiScale" in read_text("Assets/Scripts/UI/FieldUI.cs") and
            "subtitle.fontSize=" in read_text("Assets/Scripts/Story/QuietLanding.cs"),
            "UI scale and subtitle-size accessibility options must affect rendered UI.")

    android_build = read_text("Assets/Editor/FieldBuild.cs")
    require("PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;" in android_build and
            "PlayerSettings.allowedAutorotateToLandscapeLeft=true;" in android_build and
            "PlayerSettings.allowedAutorotateToLandscapeRight=true;" in android_build and
            "PlayerSettings.allowedAutorotateToPortrait=false;" in android_build and
            "PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;" in android_build,
            "Android preparation must enforce landscape orientation and disable portrait rotation.")

    comms = json.loads((ROOT / "Assets/Resources/Comms.json").read_text(encoding="utf-8"))
    comms_lines = comms.get("lines", [])
    comms_ids = {line.get("id") for line in comms_lines}
    campaign_source = read_text("Assets/Scripts/Story/CampaignContent.cs")
    legacy_caption_only_ids = {
        "dlg.ajax.memory.01", "dlg.cypher.doubt.01", "dlg.shadow.warning.01"
    }
    caption_only_voice_ids = {
        line.get("id") for line in comms_lines
        if isinstance(line, dict) and line.get("captionOnly") is True
    }
    for dialogue_id in legacy_caption_only_ids:
        require(dialogue_id in campaign_source and dialogue_id in comms_ids and
                dialogue_id in caption_only_voice_ids,
                f"Legacy caption-only dialogue must be registered and explicitly flagged: {dialogue_id}")

    # Audio inventory and event-routing checks. Text-only lines are declared by
    # Comms metadata and are never treated as missing OGG files.
    require(len(comms_lines) == len(comms_ids),
            "Comms.json contains duplicate or missing dialogue IDs.")
    for line in comms_lines:
        dialogue_id = line.get("id", "")
        require(isinstance(line.get("radio"), bool),
                f"Comms line must declare radio/local routing: {dialogue_id}")
        require(float(line.get("seconds", 0) or 0) > 0,
                f"Comms line must declare a positive subtitle duration: {dialogue_id}")
        require(isinstance(line.get("captionOnly", False), bool),
                f"Comms captionOnly metadata must be boolean: {dialogue_id}")
        if dialogue_id not in caption_only_voice_ids:
            voice_path = ROOT / "Assets/Resources/Audio/Voice" / (dialogue_id + ".ogg")
            require(voice_path.is_file() and voice_path.stat().st_size > 1000 and
                    voice_path.read_bytes()[:4] == b"OggS",
                    f"Comms line has no valid voice OGG: {dialogue_id}")

    voice_files = {p.stem for p in (ROOT / "Assets/Resources/Audio/Voice").glob("*.ogg")}
    require(voice_files == comms_ids - caption_only_voice_ids,
            "Voice OGG inventory must match all spoken Comms entries exactly.")

    for family in ("Dune", "Brush", "Shale", "Plank", "Wash", "Harness", "Brass"):
        for variation in range(1, 5):
            relative = f"Assets/Resources/Audio/SFX/{family}{variation}.ogg"
            path = ROOT / relative
            require(path.is_file() and path.read_bytes()[:4] == b"OggS",
                    f"Missing material Foley or equipment variation: {relative}")

    audio_director = read_text("Assets/Scripts/Audio/DeadEarthAudioDirector.cs")
    field_audio = read_text("Assets/Scripts/World/FieldData.cs")
    enemy_audio = read_text("Assets/Scripts/Combat/EnemyCombatBrain.cs")
    require("ResolveLegacyFootstepClipName" in audio_director and
            'Resources.Load<AudioClip>("Audio/SFX/" + legacyVariant)' in audio_director,
            "Material-specific footstep variants must be used when the AudioForge manifest is absent.")
    require('director.CrossFadeMusic(music, name, 9f, musicSessionToken)' in field_audio and
            'incoming.PlayScheduled(scheduledStart)' in audio_director and
            'activeMusicRequestKey' in audio_director and
            'activeMusic.loop == shouldLoop' in audio_director and
            'cue.startDelaySeconds' in audio_director,
            "Chapter 01 score cues must use session-idempotent DSP scheduling and manifest-controlled timing.")
    require("Mathf.Cos(eased * Mathf.PI * 0.5f)" in audio_director and
            "Mathf.Sin(eased * Mathf.PI * 0.5f)" in audio_director and
            "primary.transform.SetParent(transform, false)" in audio_director and
            "activeMusic = incoming;" in audio_director and
            "activeAmbience = incoming;" in audio_director and
            "music.Stop();" not in field_audio and "weather.Stop();" not in field_audio,
            "Music and ambience must survive scene changes and fade with equal-power envelopes.")
    asset_builder = read_text("Assets/Editor/DeadEarthAssetBatchBuilder.cs")
    asset_manifest = json.loads(read_text("Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json"))
    asset_entries = asset_manifest.get("entries", [])
    asset_ids = {entry.get("id") for entry in asset_entries}
    asset_entries_by_id = {
        entry.get("id"): entry for entry in asset_entries
        if isinstance(entry, dict) and entry.get("id")
    }
    require(len(asset_entries_by_id) == len(asset_entries),
            "Audio manifest IDs must be unique and each entry must be an object.")
    expected_audio_fallbacks = {
        "mus_three_impulses": "mus_menu",
        "mus_blacktide_pressure": "mus_suspense",
        "et_echo_trace_pulse": "et_search",
        "et_radio_carrier_lost": "et_interf",
        "et_three_impulse": "sfx_radio",
        "int_evidence_seal": "ui_evidence",
        "m_quarantine_gate": "sfx_crash",
        "m_relay_power_on": "et_search",
    }
    for audio_id, fallback_id in expected_audio_fallbacks.items():
        entry = asset_entries_by_id.get(audio_id)
        require(entry is not None and entry.get("fallbackId") == fallback_id,
                f"Generated audio event must retain its approved temporary fallback: {audio_id} -> {fallback_id}")
    generated_ids = {
        "mus_three_impulses", "mus_blacktide_pressure", "et_three_impulse",
        "et_echo_trace_pulse", "m_relay_power_on", "int_evidence_seal",
        "m_quarantine_gate", "et_radio_carrier_lost"
    }
    require(generated_ids.issubset(asset_ids) and
            "BuildIconAtlas()" in asset_builder and "BuildPrefabs()" in asset_builder and
            "BuildAudio()" in asset_builder,
            "The Red Bay asset batch builder and all generated audio manifest IDs must stay connected.")
    require(all(f'"{name}" => "{asset_id}"' in audio_director for name, asset_id in {
            "ThreeImpulse": "et_three_impulse",
            "EchoTracePulse": "et_echo_trace_pulse",
            "RelayPowerOn": "m_relay_power_on",
            "EvidenceSeal": "int_evidence_seal",
            "QuarantineGate": "m_quarantine_gate",
            "RadioCarrierLost": "et_radio_carrier_lost",
        }.items()) and
        'Score("Three_Impulses","Coast")' in read_text("Assets/Scripts/UI/TitleConsole.cs") and
        'Score("Blacktide_Pressure","Static")' in read_text("Assets/Scripts/Story/QuietLanding.cs") and
        'Invoke(nameof(PlayRelayPowerOnCue),.45f)' in read_text("Assets/Scripts/Story/QuietLanding.cs"),
        "Generated music and all six story SFX cues must be wired to the intended runtime events.")
    asset_batch_tests = read_text("Assets/Tests/EditMode/AssetBatchContractTests.cs")
    require("InventoryIconIdsAreTwentyUniqueStableNames" in asset_batch_tests and
            "GeneratedMusicAndStorySfxAreRegistered" in asset_batch_tests,
            "The generated inventory atlas and audio manifest must have EditMode contract tests.")
    require('Resources.Load<AudioClip>("Audio/SFX/Rifle")' in enemy_audio and
            "director.PlayClip3D(" in enemy_audio,
            "Enemy gunfire must retain a spatial legacy fallback without the AudioForge manifest.")
    require("line.radio" in field_audio and "CaptionOnlyVoiceIds" in audio_director,
            "Radio filtering must be metadata-driven and caption-only lines must not log false missing-voice warnings.")

    audio_root = ROOT / "Assets/Resources/Audio"

    def audio_resource_exists(resources_path):
        if not isinstance(resources_path, str) or not resources_path:
            return False
        resource_base = str(audio_root / resources_path)
        # Append, rather than replace, the suffix: IDs such as dlg.archive.01
        # intentionally contain dots in the stem.
        return Path(resource_base + ".ogg").is_file() or Path(resource_base + ".wav").is_file()

    # Every manifest key must resolve to its own payload or an explicit, installed
    # one-hop fallback. This catches silent score/SFX entries before a Unity build.
    for entry in asset_entries:
        if not isinstance(entry, dict):
            require(False, "Audio manifest contains a non-object entry.")
            continue
        if audio_resource_exists(entry.get("resourcesPath")):
            continue
        fallback_id = entry.get("fallbackId")
        fallback = asset_entries_by_id.get(fallback_id)
        require(
            fallback is not None and not fallback.get("fallbackId") and
            audio_resource_exists(fallback.get("resourcesPath")),
            "Audio manifest resource has no installed direct payload or valid one-hop fallback: " +
            str(entry.get("id", "<missing-id>"))
        )

    audio_files = list(audio_root.rglob("*.ogg"))
    for path in audio_files:
        require(path.stat().st_size > 1000 and path.read_bytes()[:4] == b"OggS",
                f"Invalid or truncated OGG asset: {path.relative_to(ROOT)}")
    if not exists("Assets/Resources/Audio/DEAD-EARTH_AUDIO/audio_manifest.json"):
        warnings.append("AudioForge manifest and 293 design assets are not imported; runtime uses legacy fallbacks.")
    physiological_root = audio_root / "DEAD-EARTH_AUDIO" / "PLAYER"
    physiological_files = list((physiological_root / "BREATHING").glob("*.wav"))
    physiological_files += list((physiological_root / "HEARTBEAT").glob("*.wav"))
    physiological_names = {p.stem for p in physiological_files}
    if len(physiological_names) != 16:
        warnings.append(
            f"NeuroBodyAudio physiological audio is not fully imported ({len(physiological_names)}/16 WAV assets); "
            "run the checksum-verified Physiological Audio Pack v1 Unity installer before Play Mode listening QA."
        )
    warnings.append("Enemy profile voice-callout assets are intentionally unassigned until actor VO is recorded.")

    quiet_landing = read_text("Assets/Scripts/Story/QuietLanding.cs")
    require("dlg.ajax.memory.01" in quiet_landing and "dlg.cypher.doubt.01" in quiet_landing and
            "dlg.shadow.warning.01" in quiet_landing,
            "Chapter 01 narrative beats must be triggered by stable gameplay events.")

    field_shader = read_text("Assets/Resources/Field.shader")
    require('Name "ShadowCaster"' in field_shader and 'Name "DepthOnly"' in field_shader,
            "Field shader must provide explicit URP shadow-caster and depth-only passes.")
    require("CBUFFER_START(UnityPerMaterial)" in field_shader and "UsePass " not in field_shader,
            "Field shader passes must share an SRP-Batcher-compatible material buffer.")

    settings_facade = read_text("Assets/Scripts/Settings/GameSettings.cs")
    settings_service = read_text("Assets/Scripts/Settings/GameSettingsService.cs")
    require("GameSettingsService.Instance.Current" in settings_facade and
            "MigrateLegacyPlayerPrefs" in settings_service and "SaveAndApply()" in settings_service,
            "GameSettingsService must be the single settings owner with legacy migration.")
    require("services.AddComponent<GameSettingsService>()" in read_text("Assets/Scripts/UI/FieldUI.cs"),
            "GameSettingsService must be bootstrapped before gameplay/UI settings are read.")

    settings_ui = read_text("Assets/Scripts/UI/FieldUI.cs")
    glyph_source = read_text("Assets/Scripts/UI/MenuGlyph.cs")
    hud_item = read_text("Assets/Scripts/Input/MobileHudLayoutItem.cs")
    hud_controller = read_text("Assets/Scripts/Input/MobileHudLayoutController.cs")
    require("AddSliderCard" in settings_ui and
            "MenuGlyphKind.Accessibility" in settings_ui and
            "Action editHud = null" in settings_ui,
            "Player settings must expose categorized slider controls, category icons and the mobile HUD editor entry.")
    require("MenuGlyphKind.Audio" in glyph_source and
            "MenuGlyphKind.Controls" in glyph_source and
            "MenuGlyphKind.Gameplay" in glyph_source,
            "Settings category icons must be provided by the original vector glyph component.")
    require("MakeHudEditable(" in settings_ui and
            "Configure(MobileHudLayoutController owner, string id)" in hud_item and
            "AdjustSelectedScale(" in hud_controller and
            'ui.Settings(SettingsPage,Pause,BeginHudEdit)' in read_text("Assets/Scripts/Story/QuietLanding.cs"),
            "The runtime mobile HUD must be connected to the player-facing drag/resize editor.")

    require("CurrentSchemaVersion = 4" in settings_service and
            "subtitleBackgroundOpacity" in settings_service and
            "highContrastUI" in settings_service and
            "uiScale = ClampFinite(d.uiScale, 1f, 0.9f, 1.25f)" in settings_service,
            "Settings schema 4 must preserve and clamp the new interface and subtitle preferences.")
    require("AdjustOpacity(float delta)" in hud_item and
            "SaveProfile(int slot)" in hud_controller and
            "LoadProfile(int slot)" in hud_controller and
            "DE_HUD_PROFILE_" in hud_controller,
            "The HUD editor must support per-control opacity and three persistent profile slots.")
    require("CaptionBody" in read_text("Assets/Scripts/World/FieldData.cs") and
            "subtitleSpeakerNames" in read_text("Assets/Scripts/Story/QuietLanding.cs") and
            "subtitleBackgroundOpacity" in read_text("Assets/Scripts/Story/QuietLanding.cs"),
            "Subtitle body, speaker label and backing opacity must be independently rendered.")
    require("MenuGlyphKind.Interface" in glyph_source and
            "rootGroup.alpha = v" in settings_ui and
            "p.touchFeedback" in settings_ui,
            "Interface icon, global opacity and touch-feedback settings must be wired.")

    version_path = ROOT / "ProjectSettings/ProjectVersion.txt"
    manifest_path = ROOT / "Packages/manifest.json"
    require(version_path.is_file(), "Missing ProjectSettings/ProjectVersion.txt")
    require(manifest_path.is_file(), "Missing Packages/manifest.json")

    version = read_text("ProjectSettings/ProjectVersion.txt")
    require("m_EditorVersion: 6000.7.1f1" in version,
            "Unity Editor must stay pinned to 6000.7.1f1; update CI and compatibility review together.")

    dependencies = {}
    if manifest_path.is_file():
        try:
            manifest = json.loads(read_text("Packages/manifest.json"))
            dependencies = manifest.get("dependencies", {})
            require(isinstance(dependencies, dict),
                    "Packages/manifest.json must contain a dependencies object.")
            require("com.unity.render-pipelines.universal" in dependencies,
                    "URP must remain an explicit project dependency.")
            require("com.unity.test-framework" in dependencies,
                    "Unity Test Framework must remain an explicit project dependency.")
            require(dependencies.get("com.unity.animation.rigging") == "6.7.0",
                    "Runtime weapon IK must use the Unity 6 released Animation Rigging 6.7.0 package.")
        except (json.JSONDecodeError, OSError) as exc:
            errors.append(f"Invalid package manifest: {exc}")

    required_paths = [
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/Chapter01.unity",
        "Assets/Resources/Landing.json",
        "Assets/Scripts/Story/QuietLanding.cs",
        "Assets/Scripts/World/FieldModels.cs",
        "Assets/Scripts/Combat/WeaponHandlingMath.cs",
        "Assets/Scripts/Combat/WeaponMechanicalAnimator.cs",
        "Assets/Scripts/Characters/WeaponHandlingRig.cs",
        "Assets/Scripts/Save/AdventureSaveSystem.cs",
        "Assets/Editor/FieldBuild.cs",
        "Assets/Tests/PlayMode/LandingIntegration.cs",
    ]
    for relative in required_paths:
        require(exists(relative), f"Missing canonical Unity project file: {relative}")

    retired_roots = ("DEAD-EARTH", "IMPORT_EXTRACTED", "SourceIntake")
    restored_retired = [name for name in retired_roots if (ROOT / name).exists()]
    require(not restored_retired,
            "Retired duplicate/archive-intake trees are present: " + ", ".join(restored_retired))
    require(not (ROOT / "ArtSource/Quarantine/LowPolyWeaponCandidates").exists(),
            "Obsolete low-poly weapon quarantine must not return to the tracked tree.")

    missing_meta = []
    for source in (ROOT / "Assets").rglob("*.cs"):
        if not Path(str(source) + ".meta").is_file():
            missing_meta.append(source.relative_to(ROOT).as_posix())
    require(not missing_meta,
            "C# assets missing stable .meta files: " + ", ".join(missing_meta[:20]))

    model_meta_paths = list((ROOT / "Assets/Resources/Models").glob("*.bytes.meta"))
    missing_models = []
    invalid_models = []
    for meta in model_meta_paths:
        payload = meta.with_suffix("")
        if not payload.is_file():
            missing_models.append(payload.name)
            continue
        header = payload.read_bytes()[:12]
        if len(header) != 12 or header[:4] != b"glTF" or struct.unpack("<I", header[4:8])[0] != 2:
            invalid_models.append(payload.name + " (invalid GLB 2.0 header)")
            continue
        if struct.unpack("<I", header[8:12])[0] != payload.stat().st_size:
            invalid_models.append(payload.name + " (GLB length mismatch)")
        # The canonical Unity payload is the committed .bytes file itself.
        # Do not depend on a removed web/exporter project as an audit source.
    require(not missing_models,
            "Missing Resources/Models payloads: " + ", ".join(missing_models[:20]))
    require(not invalid_models,
            "Invalid or non-identical model payloads: " + ", ".join(invalid_models[:20]))

    try:
        landing = json.loads(read_text("Assets/Resources/Landing.json"))
        required_models = {item["model"] for item in landing.get("targets", [])}
        required_models.update(item["model"] for item in landing.get("enemies", []))
        required_models.update(item["kind"] for item in landing.get("props", []))
        absent = sorted(name for name in required_models
                        if not (ROOT / f"Assets/Resources/Models/{name}.bytes").is_file()
                        or not (ROOT / f"Assets/Resources/Models/{name}.bytes.meta").is_file())
        require(not absent, "Landing.json model references lack payload/meta: " + ", ".join(absent))
    except (json.JSONDecodeError, KeyError, TypeError) as exc:
        errors.append(f"Invalid Landing.json model manifest: {exc}")

    expected_weapon_visuals = {
        "K9": "K9",
        "AR4": "AR4",
        "ViperSMG": "ViperSMG",
        "Breach12": "Breach12",
        "SentinelAR": "SentinelAR",
        "Longwatch": "Longwatch",
    }
    weapon_visual_root = ROOT / "Assets/Resources/Models/Imported/Weapons"
    combat_item_root = ROOT / "Assets/Resources/Models/Imported/CombatItems"
    field_models = read_text("Assets/Scripts/World/FieldModels.cs")
    require('Resources.Load<GameObject>("Models/Imported/Weapons/" + name)' in field_models,
            "FieldModels must resolve imported weapon GLBs through Resources.")
    require('Resources.Load<GameObject>("Models/Imported/CombatItems/" + name)' in field_models,
            "FieldModels must resolve imported combat-item GLBs through Resources.")
    for weapon_id, model_key in expected_weapon_visuals.items():
        weapon_text = read_text(f"Assets/Resources/Weapons/{weapon_id}.asset")
        require(re.search(r"^\s*visualModelName:\s*" + re.escape(model_key) + r"\s*$",
                          weapon_text, re.MULTILINE) is not None,
                f"{weapon_id} must keep its stable visual-model mapping to {model_key}.")
        model_path = weapon_visual_root / f"{model_key}.glb"
        valid_glb = model_path.is_file() and model_path.read_bytes()[:4] == b"glTF"
        require(valid_glb,
                f"{weapon_id} visual resource is missing or is not a GLB 2.0 payload: {model_path.relative_to(ROOT)}")

    # Read source geometry once for the animation-profile contract below. The full
    # provenance validator later in this function repeats strict schema/license checks.
    try:
        handling_manifest = json.loads(read_text("Documentation/Production/WEAPON_ASSET_IMPORT_MANIFEST.json"))
        manifest_assets = {asset["id"]: asset for asset in handling_manifest.get("assets", [])}
    except (json.JSONDecodeError, KeyError, TypeError, OSError):
        manifest_assets = {}

    # P1 weapon handling: guard actual runtime wiring and the six imported node profiles.
    handling_math = read_text("Assets/Scripts/Combat/WeaponHandlingMath.cs")
    mechanical_animator = read_text("Assets/Scripts/Combat/WeaponMechanicalAnimator.cs")
    handling_rig = read_text("Assets/Scripts/Characters/WeaponHandlingRig.cs")
    weapon_controller = read_text("Assets/Scripts/Combat/WeaponController.cs")
    field_actor = read_text("Assets/Scripts/Characters/FieldActor.cs")
    actor_embodiment = read_text("Assets/Scripts/Characters/ActorEmbodiment.cs")
    require("StepSecondOrder" in handling_math and "ClampTwoBoneTarget" in handling_math and
            "QuantizeCentisecond" in handling_math,
            "Weapon handling math must include stable spring, reachable-annulus and 10 ms event timing.")
    require("TwoBoneIKConstraint" in handling_rig and "RigBuilder" in handling_rig and
            "SetWeaponPoseOwned" in handling_rig and "DefaultExecutionOrder(-100)" in handling_rig and
            "supportArm.data=data; supportArm.weight=0f;" in handling_rig,
            "Weapon support arm must use ordered Animation Rigging TwoBoneIK, remain inert until grip-bound, and own its procedural pose phase.")
    input_service = read_text("Assets/Scripts/Input/MobileInputService.cs")
    require("[DefaultExecutionOrder(-400)]" in input_service and
            "[DefaultExecutionOrder(-300)]" in weapon_controller and
            "[DefaultExecutionOrder(-200)]" in mechanical_animator and
            "[DefaultExecutionOrder(-100)]" in handling_rig,
            "Input, weapon state, mechanical animation and IK targets must update in deterministic pre-RigBuilder order.")
    require("AdvanceReloadTimeline()" in weapon_controller and
            "AdvanceHandlingDynamics(dt)" in weapon_controller and
            "SetReloadProgress(progress" in weapon_controller and
            "reloadShellsCommitted + 0.72f" in weapon_controller,
            "Reload and recoil transforms must advance in the same frame before Animation Rigging scene sync.")
    require("RestoreBoneChannel(ActorBone.LeftUpperArm)" in actor_embodiment,
            "Weapon IK ownership must clear stale procedural arm offsets.")
    require("CommitReloadAmmo" in weapon_controller and "SetReloadProgress" in weapon_controller and
            "UpdateCameraMotion" in weapon_controller and "StepSecondOrder" in weapon_controller,
            "WeaponController must use phase-driven reload, physical recoil and camera inertia.")
    require("Weapon.PlayEquipAnimation()" in field_actor and
            "handlingAnatomy" in field_actor,
            "FieldActor must initialize the anatomical IK rig and trigger equip presentation.")
    require("weaponHandlingRig.Initialize(animatorRig, enemyAnatomy, embodiment)" in field_actor and
            "npcWeaponAnimator.OnShot(rifle.RoundsPerMinute, rifle.Recoil)" in field_actor,
            "NPCs must use the shared weapon grip IK and animate mechanical nodes from actual brain shot events.")
    require("if (!weaponPoseOwned)" in actor_embodiment,
            "ActorEmbodiment arm pose channels must not overwrite the IK animation job.")
    require("ExtendedBoltCycle" in mechanical_animator,
            "Longwatch's longer bolt-mesh action must be represented explicitly, not mislabelled as hand-operated IK.")
    profile_ids = ("K9", "AR4", "SentinelAR", "ViperSMG", "Breach12", "Longwatch")
    for weapon_id in profile_ids:
        require('case "' + weapon_id + '"' in mechanical_animator,
                f"{weapon_id} requires an explicit mechanical animation calibration.")
    expected_action_nodes = {
        "K9": "slide",
        "AR4": "bolt",
        "SentinelAR": "bolt",
        "ViperSMG": "bolt",
        "Breach12": "bolt",
        "Longwatch": "bolt",
    }
    for weapon_id, node_name in expected_action_nodes.items():
        node_names = manifest_assets[weapon_id].get("geometry", {}).get("nodeNames", [])
        require(node_name in node_names and "trigger" in node_names,
                f"{weapon_id} imported geometry lacks the calibrated action/trigger mesh nodes.")
    require(dependencies.get("com.unity.animation.rigging") == "6.7.0",
            "Animation Rigging dependency is not pinned to the validated Unity 6 package version.")

    expected_combat_items = ("CombatKnife", "FragGrenade", "SmokeGrenade", "FlashGrenade")
    for item_id in expected_combat_items:
        item_path = combat_item_root / f"{item_id}.glb"
        require(item_path.is_file() and item_path.read_bytes()[:4] == b"glTF",
                f"Combat-item visual is missing or is not GLB 2.0: {item_path.relative_to(ROOT)}")

    try:
        weapon_manifest = json.loads(read_text("Documentation/Production/WEAPON_ASSET_IMPORT_MANIFEST.json"))
        required_ids = set(expected_weapon_visuals) | set(expected_combat_items)
        manifest_assets = {asset["id"]: asset for asset in weapon_manifest.get("assets", [])}
        require(set(manifest_assets) == required_ids,
                "Weapon asset provenance manifest must cover all six firearms, knife and three grenades.")
        require(weapon_manifest.get("upstreamCommit") == "7c5f6917fe050211ab05974baa646a0cf0bbe113",
                "Weapon asset intake must remain pinned to the reviewed immutable upstream commit.")
        require(weapon_manifest.get("sourceTextureResolution") == 4096 and
                weapon_manifest.get("runtimeTextureResolution") == 2048,
                "Weapon source masters must retain native 4K maps and Android runtime derivatives must be 2K.")
        for asset_id, asset in manifest_assets.items():
            require(asset.get("license") in ("CC BY 4.0", "CC0 1.0"),
                    f"{asset_id} has no approved free asset license recorded.")
            require(all(tuple(image.get("resolution", [])) == (2048, 2048)
                        for image in asset.get("runtimeImages", [])) and
                    len(asset.get("runtimeImages", [])) >= 3,
                    f"{asset_id} runtime PBR maps must be complete 2K textures.")
            if asset.get("kind") == "weapon":
                require(asset.get("muzzleLocalPositionSourceAxisMinusZMetres") is not None,
                        f"{asset_id} must record its geometry-derived muzzle marker.")
    except (json.JSONDecodeError, KeyError, TypeError, OSError) as exc:
        errors.append(f"Invalid weapon asset provenance manifest: {exc}")

    campaign_art_names = (
        "AjaxField", "CoastToForest", "Blacksite", "CypherRadio", "DispersalCore",
        "EldraskiLab", "ShadowRecon", "EchoTraceDevice", "EnemyPatrol",
    )
    campaign_art_root = ROOT / "Assets/Resources/Art/Campaign"
    missing_campaign_art = [
        name for name in campaign_art_names
        if not (campaign_art_root / f"{name}.jpg").is_file()
        or not (campaign_art_root / f"{name}.jpg.meta").is_file()
    ]
    require(not missing_campaign_art,
            "Campaign dossier art lacks image/meta: " + ", ".join(missing_campaign_art))
    try:
        art_manifest = json.loads(read_text("Documentation/Production/CAMPAIGN_ART_MANIFEST.json"))
        manifest_names = {Path(item["runtimeFile"]).stem for item in art_manifest.get("assets", [])}
        require(manifest_names == set(campaign_art_names),
                "Campaign art manifest must describe all nine canonical art resources.")
    except (json.JSONDecodeError, KeyError, TypeError, OSError) as exc:
        errors.append(f"Invalid campaign art provenance manifest: {exc}")
    title_console = read_text("Assets/Scripts/UI/TitleConsole.cs")
    require("DrawCampaignDossier()" in title_console and
            'Resources.Load<Texture2D>("Art/Campaign/"+art[index])' in title_console and
            'Resources.Load<Texture2D>("Art/Campaign/EchoTraceDevice")' in title_console and
            "LoadDossierArt(" in title_console and
            all(f'"{name}"' in title_console for name in
                ("AjaxField", "ShadowRecon", "EldraskiLab", "CypherRadio", "EnemyPatrol")),
            "Campaign art must be wired into chapter cards, character dossiers and Echo Trace archive UI.")

    class_declarations = {}
    for source in (ROOT / "Assets/Scripts").rglob("*.cs"):
        text = source.read_text(encoding="utf-8")
        for match in re.finditer(r"\bclass\s+(GameSettingsData)\b", text):
            class_declarations.setdefault(match.group(1), []).append(source.relative_to(ROOT).as_posix())
    for name, paths in class_declarations.items():
        require(len(paths) == 1, f"Duplicate {name} declarations: " + ", ".join(paths))

    quiet_landing = read_text("Assets/Scripts/Story/QuietLanding.cs")
    # The runtime uses a guarded index to access an aligned object list; that is
    # not mission dispatch. Require the actual objective-id route and reject
    # numeric positional branches or switch statements.
    positional_dispatch = (
        re.search(r"\b(?:if|while)\s*\(\s*index\s*==\s*\d+", quiet_landing) or
        re.search(r"\bswitch\s*\(\s*index\s*\)", quiet_landing)
    )
    require(not positional_dispatch and
            "var ids=Director.CurrentMission.objectiveIds;" in quiet_landing and
            "Array.IndexOf(ids,v.id)" in quiet_landing and
            "Director.IsObjectiveComplete(v.id)" in quiet_landing,
            "QuietLanding must route mission-specific behavior by stable objective IDs, not array positions.")
    for objective_id in ("shore.reach_relay", "shore.medkit", "shore.cache",
                         "forest.free_eldraski", "forest.trace", "escape.smoke"):
        require(objective_id in quiet_landing,
                f"QuietLanding stable objective contract missing: {objective_id}")

    weapon_source = read_text("Assets/Scripts/Combat/WeaponDefinition.cs")
    require(len(re.findall(r"\bpublic\s+float\s+NoiseRadius\s*=>", weapon_source)) == 1,
            "WeaponDefinition must expose exactly one NoiseRadius property.")

    audio_director = read_text("Assets/Scripts/Audio/DeadEarthAudioDirector.cs")
    audio_emitter = read_text("Assets/Scripts/Audio/CharacterAudioEmitter.cs")
    audio_tests = read_text("Assets/Tests/PlayMode/AudioAcousticPropagationTests.cs")
    enemy_brain_audio = read_text("Assets/Scripts/Combat/EnemyCombatBrain.cs")
    require("state.FollowSource = loop && sourceRoot" in audio_director and
            "state.SourceRoot.TransformPoint(state.SourceLocalPosition)" in audio_director and
            "CharacterAttachedLoopFollowsActorInWorldSpace" in audio_tests,
            "Looped 3D actor audio must follow its emitter while one-shots remain fixed, with a PlayMode regression test.")
    require("AudioAcousticPropagation.Evaluate(" in audio_director and
            "AudioAcousticPropagation.Evaluate(" in enemy_brain_audio and
            "AudioAcousticSurface" in read_text("Assets/Scripts/Audio/AudioAcousticSurface.cs") and
            "PlayClip3D(" in audio_emitter,
            "Rendering and enemy hearing must share geometry-based acoustic propagation.")

    island_source = read_text("Assets/Scripts/World/LandingIsland.cs")
    require(not exists("Assets/Scripts/World/RedBayVista.cs") and
            "RedBayVista.Build" not in island_source and "FloorLegacy" not in island_source,
            "The old low-poly vista and 36 x 288 m legacy floor must remain retired.")
    for marker in ("FloorScaled(level)", "expandedRedBayWorld ? 1024f : 36f",
                   "expandedRedBayWorld ? 1024f : 288f", "RED BAY | 1 km Open World",
                   "openWorldNavigation.Activate()"):
        require(marker in island_source, f"Continuous Red Bay world integration missing: {marker}")
    model_source = read_text("Assets/Scripts/World/FieldModels.cs")
    for marker in ("LoadSector(", "UnloadSector(", "ActivePropCount", "UpdateNavMeshDataAsync"):
        require(marker in island_source, f"World streaming/navigation contract missing: {marker}")
    require("MaxPooledInstancesPerModel" in model_source and "public void Despawn(" in model_source,
            "World model instances must use a bounded pool.")
    require("ActiveWorldPropCount" in read_text("Assets/Tests/PlayMode/LandingIntegration.cs"),
            "PlayMode suite must cover world-sector streaming.")
    world_builder = read_text("Assets/Editor/RedBayOpenWorldBuilder.cs")
    require(exists("Assets/Editor/RedBayOpenWorldBuilder.cs.meta") and
            "Assemble Red Bay Open World (1 km)" in world_builder,
            "Red Bay open-world builder must exist and carry stable Unity metadata.")
    realism_builder = read_text("Assets/Editor/RedBayRealismAssetBuilder.cs")
    require('GetSurfaceMaterial("SaltConcrete")' in world_builder and
            'GetSurfaceMaterial("OxideSteel")' in world_builder and
            'GetSurfaceMaterial("WeatheredTimber")' in world_builder,
            "Landmark geometry must reuse the shared PBR surface library.")
    require("BuildArchitectureLODPass()" in realism_builder and
            "new LOD(.42f,lod0)" in realism_builder and
            "new LOD(.08f,lod1)" in realism_builder,
            "Story-building LOD0/LOD1 silhouette generation is missing.")

    for marker in ("HeightResolution = 1025", "AlphaResolution = 1024",
                   "TreeCount = 2800", "treeMaximumFullLODCount = 300", "IsClearTreePoint(wx,wz)",
                   "const int stride = 2;", "AddLandmarkNavigationSources(root.transform, terrainNavExclusions)",
                   "Bridge approach ramp A", "Bridge approach ramp B", "BuildSplatmap", "BuildNavigationSource",
                   "BuildNavMeshData", "RedBay_OpenWorld.prefab",
                   "RedBayRealismAssetBuilder.BuildForOpenWorld(terrain)",
                   "RedBayPropPackBuilder.BuildAll()", "InstantiateOpenWorldDetailPass",
                   "AddWorldArchitecture", "AddPropPackDressing",
                   "BuildTreeStructureMesh", "BuildTreeCanopyMesh", "BuildOutpostLOD1", "TerrainPad",
                   "500-point", "Fisherman's Cove", "Black Pine Radar Station",
                   "Flooded River Crossing", "Ridge Watchtower", "The Salt Wreck"):
        require(marker in world_builder,
                f"Red Bay open-world content contract missing: {marker}")
    nav_bootstrap = read_text("Assets/Scripts/World/RedBayNavMeshBootstrap.cs")
    require(exists("Assets/Scripts/World/RedBayNavMeshBootstrap.cs.meta") and
            "NavMesh.AddNavMeshData(navMeshData)" in nav_bootstrap and
            "instance.Remove()" in nav_bootstrap,
            "Red Bay baked navigation must be activated and released safely.")
    require(exists("Documentation/RED_BAY_OPEN_WORLD.md"),
            "Red Bay open-world build and validation gates must be documented.")


    require("UpdateNavMeshDataAsync" in island_source and "ActivateNavigation()" in island_source,
            "World navigation must build asynchronously and activate only after completion.")
    require("while (!island.NavigationReady)" in read_text("Assets/Scripts/Story/QuietLanding.cs"),
            "Chapter startup must wait for navigation before spawning NavMesh agents.")

    input_source = read_text("Assets/Scripts/Input/MobileInputService.cs")
    require("public bool JumpHeld" in input_source and "SetJump(bool held)" in input_source,
            "Mobile jump input must expose a held state and release it safely.")

    movement_source = read_text("Assets/Scripts/Player/ThirdPersonExplorer.cs")
    for marker in ("airAcceleration", "jumpReleaseGravityMultiplier", "maximumFallSpeed"):
        require(marker in movement_source, f"Movement feel contract missing: {marker}")
    for marker in ("public float GroundSpeed", "public float Stride",
                   "public event System.Action Jumped", "public event System.Action Landed",
                   "Jumped?.Invoke()", "Landed?.Invoke()"):
        require(marker in movement_source, f"Movement feedback contract missing: {marker}")

    require("SetVisualState" in read_text("Assets/Scripts/UI/FieldPad.cs") and
            "FIELD DISPLAY UNAVAILABLE" in read_text("Assets/Scripts/UI/FieldUI.cs"),
            "Touch controls need pressed-state feedback and missing art must fail gracefully.")

    hud_graphic = read_text("Assets/Scripts/UI/FieldHudGraphic.cs")
    require("class FieldHudGraphic : Image" in hud_graphic and
            "protected override void OnPopulateMesh" in hud_graphic and
            "IconKind.Fire" in hud_graphic and "IconKind.Aim" in hud_graphic,
            "The survival HUD must use a custom vector graphic and retain weapon action icons.")
    require("HudPad(" in read_text("Assets/Scripts/UI/FieldUI.cs") and
            "HudAction(" in read_text("Assets/Scripts/UI/FieldUI.cs") and
            "MeterFill(" in read_text("Assets/Scripts/UI/FieldUI.cs") and
            "UpdateHealthReadout()" in read_text("Assets/Scripts/Story/QuietLanding.cs") and
            "SurvivalHudVectorIconsAndHealthMeterTrackLiveHealth" in
                read_text("Assets/Tests/PlayMode/LandingIntegration.cs"),
            "The live HUD must bind vector controls and health meter to gameplay state.")

    require("BindVisuals(" in read_text("Assets/Scripts/Characters/FieldActor.cs") and
            "FindMuzzle(" in read_text("Assets/Scripts/Combat/WeaponController.cs"),
            "Player weapon visuals must bind a muzzle and recoil pivot at equip time.")

    enemy_brain = read_text("Assets/Scripts/Combat/EnemyCombatBrain.cs")
    for marker in ("BrainState.Search", "UpdateSearch()", "SetSearchDestination()",
                   "ReturnToPatrol()"):
        require(marker in enemy_brain, f"Enemy investigation/search contract missing: {marker}")
    require("public float Pan =>" in enemy_brain,
            "Enemy AI must expose relative bearing for spatial audio.")
    field_actor = read_text("Assets/Scripts/Characters/FieldActor.cs")
    require("bus.Footfall(" in field_actor and "Brain.Pan" in field_actor and
            "Weapon.BlockUntil(" in field_actor,
            "Field actors must connect footstep audio, enemy bearing and weapon swap lockout.")
    field_audio = read_text("Assets/Scripts/World/FieldData.cs")
    require("public void Footfall(" in field_audio and "source.panStereo" in field_audio and
            'Load("SFX/Select")' in field_audio,
            "Footstep audio must be spatialized and retain a safe resource fallback.")
    require("public void BlockUntil(" in read_text("Assets/Scripts/Combat/WeaponController.cs"),
            "Weapon swaps must prevent an immediate accidental shot.")

    weapon_controller = read_text("Assets/Scripts/Combat/WeaponController.cs")
    require("PerceptionNoiseBus.Emit" in weapon_controller and "CombatNoiseBus.Emit" not in weapon_controller,
            "Weapon fire must publish one perception stimulus, not duplicate the same shot on two buses.")

    checkpoint = read_text("Assets/Scripts/Save/PlayerCheckpointController.cs")
    for marker in ("LoadChapter(destinationScene)", "RestoreControlAfterRecoveryFailure",
                   "CaptureCurrentPosition", "RespawnRoutine"):
        require(marker in checkpoint, f"Checkpoint recovery contract missing: {marker}")
    require("string destinationScene" in checkpoint,
            "Checkpoint destinationScene must be declared locally.")
    require("Vector3 destination" in checkpoint,
            "Checkpoint destination must be declared locally.")

    # Conservative static validation only. A Python text scan is not a C# parser.
    has_lock = exists("Packages/packages-lock.json")
    has_project_settings = exists("ProjectSettings/ProjectSettings.asset")
    has_test_asmdef = any((ROOT / "Assets").rglob("*.asmdef"))
    has_scenes = exists("Assets/Scenes/MainMenu.unity") and exists("Assets/Scenes/Chapter01.unity")
    unity_tests_ready = bool(has_lock and has_project_settings and has_test_asmdef and has_scenes and not errors)
    android_build_ready = bool(unity_tests_ready and exists("Assets/Editor/FieldBuild.cs"))

    blockers = []
    if not has_lock:
        blockers.append("Packages/packages-lock.json is not committed; resolve packages in the pinned Unity Editor.")
    if not has_project_settings:
        blockers.append("ProjectSettings/ProjectSettings.asset is not committed; capture Editor-generated settings.")
    if not has_test_asmdef:
        blockers.append("No Unity test assembly definition was found.")
    if not has_scenes:
        blockers.append("MainMenu and Chapter01 scenes are both required.")

    if args.strict_production and blockers:
        errors.extend(blockers)

    if args.github_output:
        with Path(args.github_output).open("a", encoding="utf-8") as stream:
            stream.write(f"unity_tests_ready={'true' if unity_tests_ready else 'false'}\n")
            stream.write(f"android_build_ready={'true' if android_build_ready else 'false'}\n")

    if errors:
        print("DEAD-EARTH repository validation FAILED:")
        for error in errors:
            print(f" - {error}")
        if blockers:
            print("Production readiness blockers:")
            for blocker in blockers:
                print(f" - {blocker}")
        return 1

    print("DEAD-EARTH repository validation PASSED (static checks only).")
    print(f"Audio inventory: {len(audio_files)} OGG files; {len(voice_files)} spoken VO clips; {len(caption_only_voice_ids)} intentional caption-only beats.")
    print(f"Physiological audio payload: {len(physiological_names)}/16 WAV assets present.")
    for warning in warnings:
        print(f"AUDIO WARNING: {warning}")
    print(f"Unity tests ready: {'yes' if unity_tests_ready else 'no'}")
    print(f"Android build ready: {'yes' if android_build_ready else 'no'}")
    for blocker in blockers:
        print(f"READINESS BLOCKER: {blocker}")
    print("Static validation is not a Unity compile, test run, Android build, or device QA.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
