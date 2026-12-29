#!/usr/bin/env python3
"""Convert DEAD-EARTH's reviewed Ara character recipes to Ara CLI HumanParams JSON.

The Ara web-app recipe format nests settings in 'params'. The headless CLI
expects the complete HumanParams object at the JSON root, so this adapter
merges the pinned generator defaults/preset profile with the DEAD-EARTH
overrides and converts ageYears to Ara's normalized 0..1 age domain.
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path
from typing import Any

PRESETS: dict[str, dict[str, Any]] = {
    "The Soldier": {
        "gender": 1, "age": 0.55, "muscle": 0.8, "weight": 0.55, "height": 0.5,
        "african": 0.3, "asian": 0.1, "caucasian": 0.6,
        "hair": "buzz", "facialHair": "stubble", "eyebrows": "eyebrow003",
        "outfit": "none", "top": "fatigue_shirt", "bottom": "fatigue_pants",
        "shoes": "combat_boots", "accessories": ["tactical_vest", "helmet", "belt"],
    },
    "The Wasteland Survivor": {
        "gender": 0.9, "age": 0.62, "muscle": 0.75, "weight": 0.4,
        "height": 0.5, "proportions": 0.45, "african": 0.15, "asian": 0.1,
        "caucasian": 0.75, "hair": "mohawk", "facialHair": "short_beard",
        "tattoos": ["sleeve_r"], "earrings": "small_hoops", "earringMetal": "silver",
        "eyebrows": "eyebrow005", "outfit": "none", "top": "tattered_shirt",
        "bottom": "tattered_pants", "shoes": "combat_boots",
        "accessories": ["leather_armor", "goggles", "arm_wraps", "belt", "crossed_straps"],
        "modifiers": {"chin/chin-prominent": 0.3, "head/head-square": 0.3},
    },
}

DEFAULT_PARAMS: dict[str, Any] = {
    "name": "character", "seed": 1,
    "gender": 1, "age": 0.5, "muscle": 0.6, "weight": 0.5, "height": 0.5,
    "proportions": 0.7, "attractiveness": 0.5, "makeup": 0,
    "lipstick": "auto", "eyeMakeup": "soft", "browShave": "none",
    "african": 0.1, "asian": 0.1, "caucasian": 0.8,
    "breastSize": 0.5, "breastFirmness": 0.5, "modifiers": {},
    "skin": "auto", "skinTint": "#ffffff", "eyes": "brownlight",
    "eyebrows": "eyebrow001", "eyelashes": "eyelashes01",
    "hair": "short02", "hairTint": "#ffffff", "hairColor": "#2a1e16",
    "hairSides": "auto", "hairline": "natural",
    "facialHair": "none", "beardColor": "#241a13", "tattoos": [],
    "tattooInk": "#1c2128", "earrings": "none", "earringMetal": "gold",
    "outfit": "male_casualsuit01", "top": "none", "jacket": "none",
    "bottom": "none", "underwear": True, "accessories": [],
    "garmentStyles": {}, "shoes": "shoes01", "hat": "none",
    "outfitTint": "#ffffff", "outfitPattern": "as-made", "detail": "medium",
    "rig": "game", "faceBones": True, "restPose": "A", "animations": True,
    "weapon": "none", "carry": "none", "vehicle": "none",
    "vehicleStyle": {
        "color": "#8a5535", "accentColor": "#c7b293", "seatColor": "#292827",
        "finish": "satin", "variant": "classic",
    },
    "expression": "neutral", "faceShapes": True, "speechShapes": True,
    "teeth": "teeth_base", "tongue": True,
}

def age_years_to_normalized(years: float) -> float:
    if not 1 <= years <= 90:
        raise ValueError(f"ageYears must be between 1 and 90, got {years}")
    if years < 11:
        value = ((years - 1) / 10) * 0.1875
    elif years < 25:
        value = 0.1875 + ((years - 11) / 14) * 0.3125
    else:
        value = 0.5 + ((years - 25) / 65) * 0.5
    return round(value, 6)

def build_cli_params(recipe: dict[str, Any]) -> tuple[dict[str, Any], int]:
    if recipe.get("kind") != "ara-character" or recipe.get("version") != 1:
        raise ValueError("recipe must use Ara character schema v1")
    preset = recipe.get("preset")
    if preset not in PRESETS:
        raise ValueError(f"unsupported pinned preset: {preset}")
    overrides = recipe.get("params")
    if not isinstance(overrides, dict):
        raise ValueError("recipe params must be an object")
    params = {**DEFAULT_PARAMS, **PRESETS[preset], **overrides}
    age_years = params.pop("ageYears", None)
    if age_years is not None:
        params["age"] = age_years_to_normalized(float(age_years))
    params["name"] = overrides.get("name", params.get("name", "DEAD-EARTH-character"))
    # Project weapon meshes are attached at runtime through FieldActor's WeaponR mount.
    params["weapon"] = "none"
    params["rig"] = "game"
    params["restPose"] = "T"
    params["faceBones"] = True
    params["animations"] = True
    if not isinstance(params.get("vehicleStyle"), dict):
        params["vehicleStyle"] = dict(DEFAULT_PARAMS["vehicleStyle"])
    new_face = recipe.get("newFace")
    if not isinstance(new_face, int) or isinstance(new_face, bool) or new_face < 0:
        raise ValueError("recipe needs a deterministic non-negative integer newFace seed")
    required = ("name", "gender", "age", "muscle", "weight", "height", "skin", "rig", "restPose")
    if any(key not in params for key in required):
        raise ValueError("complete HumanParams object is missing required fields")
    if not 0 <= float(params["age"]) <= 1:
        raise ValueError("normalized age must be within 0..1")
    return params, new_face

def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--recipes", type=Path, required=True)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    rows = []
    for recipe_path in sorted(args.recipes.glob("*.ara-character.json")):
        recipe = json.loads(recipe_path.read_text(encoding="utf-8"))
        params, face_seed = build_cli_params(recipe)
        out_path = args.out / (params["name"] + ".params.json")
        out_path.write_text(json.dumps(params, indent=2, ensure_ascii=False) + chr(10), encoding="utf-8")
        rows.append({"recipe": recipe_path.name, "params": out_path.name, "preset": recipe["preset"], "newFace": face_seed})
    if not rows:
        raise SystemExit("No *.ara-character.json recipes found.")
    print(json.dumps({"prepared": len(rows), "files": rows}, indent=2))
    return 0

if __name__ == "__main__":
    raise SystemExit(main())
