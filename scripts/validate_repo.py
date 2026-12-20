#!/usr/bin/env python3
"""Static repository checks for the canonical DEAD-EARTH Unity project.

This validator deliberately does not claim to compile C# or run Unity tests.
It reports source invariants separately from Editor/package/device readiness.
"""
from pathlib import Path
import argparse
import json
import re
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
        except (json.JSONDecodeError, OSError) as exc:
            errors.append(f"Invalid package manifest: {exc}")

    required_paths = [
        "Assets/Scenes/MainMenu.unity",
        "Assets/Scenes/Chapter01.unity",
        "Assets/Scripts/Story/QuietLanding.cs",
        "Assets/Scripts/World/FieldModels.cs",
        "Assets/Scripts/Save/AdventureSaveSystem.cs",
        "Assets/Editor/FieldBuild.cs",
        "Assets/Tests/PlayMode/LandingIntegration.cs",
    ]
    for relative in required_paths:
        require(exists(relative), f"Missing canonical Unity project file: {relative}")

    # Unity's GUID-based asset references depend on adjacent .meta files.
    missing_meta = []
    for source in (ROOT / "Assets").rglob("*.cs"):
        if not Path(str(source) + ".meta").is_file():
            missing_meta.append(source.relative_to(ROOT).as_posix())
    require(not missing_meta,
            "C# assets missing stable .meta files: " + ", ".join(missing_meta[:20]))

    # The model reader consumes the byte-identical GLB payload emitted by the
    # repository exporter. Preserve existing .meta GUIDs; never synthesize data.
    model_meta_paths = list((ROOT / "Assets/Resources/Models").glob("*.bytes.meta"))
    missing_models = [p.with_suffix("") for p in model_meta_paths if not p.with_suffix("").is_file()]
    require(not missing_models,
            "Missing Resources/Models payloads: " + ", ".join(p.name for p in missing_models[:20]))

    # Detect the exact duplicate DTO that previously prevented C# compilation.
    class_declarations = {}
    for source in (ROOT / "Assets/Scripts").rglob("*.cs"):
        text = source.read_text(encoding="utf-8")
        for match in re.finditer(r"\bclass\s+(GameSettingsData)\b", text):
            class_declarations.setdefault(match.group(1), []).append(source.relative_to(ROOT).as_posix())
    for name, paths in class_declarations.items():
        require(len(paths) == 1, f"Duplicate {name} declarations: " + ", ".join(paths))

    weapon = read_text("Assets/Scripts/Combat/WeaponDefinition.cs")
    require(len(re.findall(r"\bpublic\s+float\s+NoiseRadius\s*=>", weapon)) == 1,
            "WeaponDefinition must expose exactly one NoiseRadius property.")

    checkpoint = read_text("Assets/Scripts/Save/PlayerCheckpointController.cs")
    for marker in ("LoadChapter(destinationScene)", "RestoreControlAfterRecoveryFailure",
                   "CaptureCurrentPosition", "RespawnRoutine"):
        require(marker in checkpoint, f"Checkpoint recovery contract missing: {marker}")
    require("destinationScene" not in checkpoint or "string destinationScene" in checkpoint,
            "Checkpoint destinationScene must be declared locally.")
    require("destination" not in checkpoint or "Vector3 destination" in checkpoint,
            "Checkpoint destination must be declared locally.")

    # Basic syntax sanity check catches accidental truncation without pretending
    # to replace the Unity compiler.
    for source in (ROOT / "Assets/Scripts").rglob("*.cs"):
        text = source.read_text(encoding="utf-8")
        if not text.strip():
            errors.append(f"Empty C# source file: {source.relative_to(ROOT).as_posix()}")
            continue
        # Strip comments and string/character literals before counting braces;
        # raw brace counts otherwise flag valid interpolated strings and examples.
        code = re.sub(r'//[^\\n]*|/\\*.*?\\*/|@?"(?:""|\\\\.|[^"\\\\])*"|\\x27(?:\\\\.|[^\\x27\\\\])*\\x27',
                      "", text, flags=re.DOTALL)
        if code.count("{") != code.count("}"):
            errors.append(f"Unbalanced braces in C# source: {source.relative_to(ROOT).as_posix()}")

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
        output = Path(args.github_output)
        with output.open("a", encoding="utf-8") as stream:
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
    print(f"Unity tests ready: {'yes' if unity_tests_ready else 'no'}")
    print(f"Android build ready: {'yes' if android_build_ready else 'no'}")
    for blocker in blockers:
        print(f"READINESS BLOCKER: {blocker}")
    print("Static validation is not a Unity compile, test run, Android build, or device QA.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
