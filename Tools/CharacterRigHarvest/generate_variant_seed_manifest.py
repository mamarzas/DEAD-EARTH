#!/usr/bin/env python3
"""Create deterministic, lightweight seeds for the Ara 3D Gen human pipeline.

The output is a recipe manifest only: it does not contain or claim generated
meshes, rigs, textures, or animation payloads.
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path
from typing import Any

GENERATOR_REPOSITORY = "olatunde85/3d-gen"
GENERATOR_COMMIT = "82fbaaa689d6b94fea5c05fda8edea6372c523be"
RIG_PROFILE = "game_65_mixamo_unity_humanoid"
SEED_MODULUS = 2_147_483_647  # Mersenne prime: 2^31 - 1
SEED_MULTIPLIER = 1_103_515_245


def _seed_for(index: int) -> int:
    # Multiplication by a non-zero residue is a permutation in Z_p for prime p.
    # For 1 <= index <= 10,000 (< p), this guarantees distinct, positive seeds.
    return (index * SEED_MULTIPLIER) % SEED_MODULUS


def build_manifest(count: int = 1000) -> dict[str, Any]:
    if count < 1 or count > 10000:
        raise ValueError("count must be between 1 and 10000")

    # Compact rows keep the 1,000-recipe catalog easy to version and review.
    # Columns are declared once at the manifest root rather than repeated per row.
    entries: list[list[Any]] = []
    blacktide_accumulator = 0
    blacktide_count = 0
    survivor_count = 0

    for index in range(1, count + 1):
        # Evenly distribute human appearance recipes in the 20:7 authored
        # BLACKTIDE:SURVIVORS ratio using an integer error accumulator.
        blacktide_accumulator += 20
        if blacktide_accumulator >= 27:
            faction_pool = "BLACKTIDE"
            blacktide_accumulator -= 27
            blacktide_count += 1
        else:
            faction_pool = "SURVIVORS"
            survivor_count += 1

        entries.append([
            f"DE-HUMAN-VAR-{index:04d}",
            _seed_for(index),
            faction_pool,
        ])

    return {
        "schemaVersion": 1,
        "manifestId": "dead-earth-human-variant-seeds-v1",
        "description": "Deterministic appearance-generation recipes only; no model, rig, texture or animation files are included.",
        "generator": {
            "repository": GENERATOR_REPOSITORY,
            "commit": GENERATOR_COMMIT,
            "license": {"code": "MIT", "MakeHumanCharacterData": "CC0-1.0"},
            "exportCommandTemplate": "npm run export -- --random <seed> --formats glb --detail medium --out <output-directory>",
        },
        "rigStrategy": "one_shared_skeleton_many_appearance_variants",
        "rigProfile": RIG_PROFILE,
        "detailTier": "medium",
        "status": "seed_only_no_mesh_exported",
        "generatedAssetPath": None,
        "requiresArchetypeReview": True,
        "seedAlgorithm": {
            "name": "finite_field_multiplicative_permutation_v1",
            "modulus": SEED_MODULUS,
            "multiplier": SEED_MULTIPLIER,
            "uniquenessContract": "For integer indices 1..count, count <= 10000 < modulus; multiplication by a non-zero residue modulo the prime modulus is injective.",
        },
        "entryColumns": ["id", "seed", "factionPool"],
        "targetSeedCount": count,
        "generatedModelCount": 0,
        "factionDistribution": {
            "BLACKTIDE": blacktide_count,
            "SURVIVORS": survivor_count,
            "INFECTED": 0,
            "note": "The selected generator creates human characters; infected variants require a separate approved deformation/material/animation pass and are not represented here.",
        },
        "entries": entries,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--count", type=int, default=1000)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args()
    try:
        manifest = build_manifest(args.count)
    except ValueError as exc:
        parser.error(str(exc))
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(json.dumps({
        "path": str(args.out),
        "seedCount": manifest["targetSeedCount"],
        "generatedModelCount": manifest["generatedModelCount"],
        "factionDistribution": manifest["factionDistribution"],
        "uniqueSeedCount": len({entry[1] for entry in manifest["entries"]}),
    }, indent=2, ensure_ascii=False))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
