#!/usr/bin/env python3
"""Static checks for the 34-character DEAD-EARTH expansion catalogue.

This checks authored data and repository paths only. It cannot inspect Unity
prefab serialization, skinning, Humanoid mapping, textures or runtime behavior.
Those require the Unity Editor compatibility audit.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

CATALOG_RELATIVE = Path("Assets/Resources/CharacterArchetypes/Expansion20.json")
EXPECTED_FACTIONS = {"BLACKTIDE": 20, "SURVIVORS": 7, "INFECTED": 7}
REQUIRED_TEXT_FIELDS = (
    "displayNameEn", "displayNameFa", "role", "hair", "facialHair", "face",
    "teeth", "wardrobe", "gear", "silhouette", "narrative", "generationPrompt",
    "backstory", "motivation", "secret", "characterArc", "voiceProfile", "combatBehavior",
)


def validate_catalog(catalog: dict) -> list[str]:
    errors: list[str] = []
    if not isinstance(catalog, dict):
        return ["Catalog root must be a JSON object."]
    if catalog.get("version") != 1:
        errors.append("Catalog version must be 1.")
    entries = catalog.get("entries")
    if not isinstance(entries, list) or len(entries) != 34:
        errors.append("Expansion must contain exactly 34 character entries.")
        if not isinstance(entries, list):
            return errors

    ids: set[str] = set()
    prefab_paths: set[str] = set()
    faction_counts = {key: 0 for key in EXPECTED_FACTIONS}
    for index, entry in enumerate(entries):
        label = f"entry[{index}]"
        if not isinstance(entry, dict):
            errors.append(f"{label} must be an object.")
            continue
        character_id = entry.get("id")
        if not isinstance(character_id, str) or not character_id.strip():
            errors.append(f"{label} has no character id.")
        elif character_id in ids:
            errors.append(f"Duplicate character id: {character_id}")
        else:
            ids.add(character_id)
        if isinstance(character_id, str) and "ajax" in character_id.casefold():
            errors.append(f"Expansion must not redefine the Ajax hero: {character_id}")

        for field in REQUIRED_TEXT_FIELDS:
            value = entry.get(field)
            if not isinstance(value, str) or not value.strip():
                errors.append(f"{label} is missing {field}.")

        faction = entry.get("faction")
        if faction not in EXPECTED_FACTIONS:
            errors.append(f"{label} has unknown faction: {faction!r}")
        else:
            faction_counts[faction] += 1

        if entry.get("alignment") not in {"ally", "hostile"}:
            errors.append(f"{label} has invalid alignment.")
        if faction == "SURVIVORS" and entry.get("alignment") != "ally":
            errors.append(f"{label}: SURVIVORS must be allied.")
        if faction in {"BLACKTIDE", "INFECTED"} and entry.get("alignment") != "hostile":
            errors.append(f"{label}: {faction} must be hostile.")

        prefab_path = entry.get("prefabPath")
        expected_prefix = "Assets/_Project/Art/Characters/Expansion20/"
        if not isinstance(prefab_path, str) or not prefab_path.startswith(expected_prefix):
            errors.append(f"{label} prefabPath must stay inside {expected_prefix}.")
        elif prefab_path in prefab_paths:
            errors.append(f"Duplicate prefab path: {prefab_path}")
        else:
            prefab_paths.add(prefab_path)

        prompt = entry.get("generationPrompt", "")
        if isinstance(prompt, str) and prompt and "semi-realistic" not in prompt.casefold():
            errors.append(f"{label} prompt must retain the semi-realistic art direction.")
        if faction in {"BLACKTIDE", "SURVIVORS"}:
            directive = entry.get("skinEnhancerDirective")
            if not isinstance(directive, str) or not directive.strip():
                errors.append(f"{label} is missing the final Skin Enhancer directive.")
            if not isinstance(prompt, str) or "skin enhancer" not in prompt.casefold():
                errors.append(f"{label} generationPrompt must end with the Skin Enhancer microdetail pass.")

    for faction, expected in EXPECTED_FACTIONS.items():
        if faction_counts[faction] != expected:
            errors.append(f"Expected {expected} {faction} entries; found {faction_counts[faction]}.")
    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--json-out", type=Path)
    args = parser.parse_args()
    path = args.root / CATALOG_RELATIVE
    if not path.is_file():
        print(f"ERROR: missing {CATALOG_RELATIVE}", file=sys.stderr)
        return 1
    try:
        catalog = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, UnicodeError, json.JSONDecodeError) as exc:
        print(f"ERROR: invalid character catalogue: {exc}", file=sys.stderr)
        return 1

    errors = validate_catalog(catalog)
    report = {"catalog": CATALOG_RELATIVE.as_posix(), "entries": len(catalog.get("entries", []))
              if isinstance(catalog, dict) and isinstance(catalog.get("entries"), list) else 0,
              "errors": errors, "passed": not errors,
              "model_prefabs_generated": sum(
                  1 for entry in catalog.get("entries", [])
                  if isinstance(entry, dict) and (args.root / entry.get("prefabPath", "")).is_file()
              ) if isinstance(catalog, dict) else 0}
    rendered = json.dumps(report, indent=2, ensure_ascii=False)
    print(rendered)
    if args.json_out:
        args.json_out.parent.mkdir(parents=True, exist_ok=True)
        args.json_out.write_text(rendered + "\n", encoding="utf-8")
    return 0 if not errors else 1


if __name__ == "__main__":
    raise SystemExit(main())
