#!/usr/bin/env python3
"""Validate the DEAD-EARTH 34-character asset production manifest and local GLB intake.

This audit is intentionally conservative: design definitions and external candidates
never count as locally imported models or runtime-integrated characters.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import struct
import sys
from pathlib import Path
from typing import Any

CATALOG_PATH = Path("Assets/Resources/CharacterArchetypes/Expansion20.json")
MANIFEST_PATH = Path("Assets/Resources/CharacterArchetypes/ProductionManifestV1.json")
VALID_STAGES = {
    "design_only",
    "candidate_external_unreviewed",
    "source_imported",
    "prefab_built",
    "technical_approved",
    "runtime_approved",
}
STAGE_ORDER = {name: index for index, name in enumerate((
    "design_only", "candidate_external_unreviewed", "source_imported",
    "prefab_built", "technical_approved", "runtime_approved"
))}
EXPECTED_FACTIONS = {"BLACKTIDE": 20, "SURVIVORS": 7, "INFECTED": 7}
REQUIRED_EVIDENCE = {
    "source_glb_sha256", "unity_import_report", "humanoid_avatar_report",
    "skin_weights_report", "pbr_texture_report", "lod_triangle_report",
    "animation_clip_report", "prefab_audit_report",
    "chapter01_playmode_report", "android_device_profile",
}
ROOT_PREFIX = "Assets/_Project/Art/Characters/Expansion20/"


def _safe_asset_path(value: Any, suffix: str) -> bool:
    if not isinstance(value, str) or not value.startswith(ROOT_PREFIX):
        return False
    candidate = Path(value)
    return ".." not in candidate.parts and candidate.suffix.lower() == suffix


def validate_documents(catalog: dict, manifest: dict) -> list[str]:
    errors: list[str] = []
    if not isinstance(catalog, dict) or not isinstance(manifest, dict):
        return ["Catalog and manifest roots must be JSON objects."]
    if catalog.get("version") != 1:
        errors.append("Archetype catalog version must be 1.")
    if manifest.get("schemaVersion") != 1:
        errors.append("Production manifest schemaVersion must be 1.")

    catalog_entries = catalog.get("entries")
    manifest_entries = manifest.get("entries")
    if not isinstance(catalog_entries, list) or len(catalog_entries) != 34:
        errors.append("Archetype catalog must contain exactly 34 entries.")
    if not isinstance(manifest_entries, list) or len(manifest_entries) != 34:
        errors.append("Production manifest must contain exactly 34 entries.")
    if not isinstance(catalog_entries, list) or not isinstance(manifest_entries, list):
        return errors

    catalog_by_id: dict[str, dict] = {}
    for index, entry in enumerate(catalog_entries):
        if not isinstance(entry, dict):
            errors.append(f"catalog entry[{index}] is not an object.")
            continue
        char_id = entry.get("id")
        if not isinstance(char_id, str) or not char_id.strip():
            errors.append(f"catalog entry[{index}] has no id.")
        elif char_id in catalog_by_id:
            errors.append(f"Duplicate catalog character id: {char_id}")
        else:
            catalog_by_id[char_id] = entry

    manifest_by_id: dict[str, dict] = {}
    paths: set[str] = set()
    faction_counts = {key: 0 for key in EXPECTED_FACTIONS}
    for index, entry in enumerate(manifest_entries):
        label = f"manifest entry[{index}]"
        if not isinstance(entry, dict):
            errors.append(f"{label} is not an object.")
            continue
        char_id = entry.get("id")
        if not isinstance(char_id, str) or not char_id.strip():
            errors.append(f"{label} has no id.")
            continue
        if char_id in manifest_by_id:
            errors.append(f"Duplicate manifest character id: {char_id}")
        else:
            manifest_by_id[char_id] = entry

        source = entry.get("sourceModelPath")
        prefab = entry.get("prefabPath")
        if not _safe_asset_path(source, ".glb"):
            errors.append(f"{char_id}: sourceModelPath must be a safe GLB path under {ROOT_PREFIX}.")
        if not _safe_asset_path(prefab, ".prefab"):
            errors.append(f"{char_id}: prefabPath must be a safe prefab path under {ROOT_PREFIX}.")
        if prefab in paths:
            errors.append(f"{char_id}: duplicate prefab path {prefab}.")
        elif isinstance(prefab, str):
            paths.add(prefab)

        stage = entry.get("productionStatus")
        if stage not in VALID_STAGES:
            errors.append(f"{char_id}: invalid productionStatus {stage!r}.")
        profile_ids = {p.get("id") for p in manifest.get("profiles", []) if isinstance(p, dict)}
        if entry.get("profile") not in profile_ids:
            errors.append(f"{char_id}: unknown profile {entry.get('profile')!r}.")

        source_candidate = entry.get("sourceCandidate")
        if stage == "candidate_external_unreviewed":
            if not isinstance(source_candidate, dict):
                errors.append(f"{char_id}: external-candidate stage requires sourceCandidate metadata.")
            elif source_candidate.get("reviewState") != "not_downloaded_not_imported":
                errors.append(f"{char_id}: candidate review state must remain explicitly unreviewed until intake.")
        elif source_candidate is not None and stage != "design_only":
            errors.append(f"{char_id}: external candidate metadata must not override the local intake state.")

        faction = entry.get("faction")
        if faction not in EXPECTED_FACTIONS:
            errors.append(f"{char_id}: unknown faction {faction!r}.")
        else:
            faction_counts[faction] += 1
        definition = catalog_by_id.get(char_id)
        if definition is None:
            errors.append(f"{char_id}: no matching archetype catalog entry.")
        else:
            if entry.get("prefabPath") != definition.get("prefabPath"):
                errors.append(f"{char_id}: prefab path diverges from the canonical archetype catalog.")
            if entry.get("faction") != definition.get("faction"):
                errors.append(f"{char_id}: faction diverges from the canonical archetype catalog.")
            if entry.get("displayNameEn") != definition.get("displayNameEn"):
                errors.append(f"{char_id}: English display name diverges from the canonical catalog.")
            if entry.get("sourcePrompt") != definition.get("generationPrompt"):
                errors.append(f"{char_id}: sourcePrompt must remain synchronized with the authored generationPrompt.")
            if definition.get("faction") in {"BLACKTIDE", "SURVIVORS"}:
                if entry.get("skinDetailDirective") != definition.get("skinEnhancerDirective"):
                    errors.append(f"{char_id}: human skin-detail directive differs from the canonical catalog.")

        provenance = entry.get("provenance")
        if not isinstance(provenance, dict):
            errors.append(f"{char_id}: provenance record is missing.")
        elif stage == "runtime_approved":
            if provenance.get("licenseState") != "cleared":
                errors.append(f"{char_id}: runtime approval requires licenseState='cleared'.")
            if not provenance.get("sha256"):
                errors.append(f"{char_id}: runtime approval requires a source SHA-256.")

        if stage == "runtime_approved":
            evidence = entry.get("acceptanceEvidence")
            if not isinstance(evidence, dict):
                errors.append(f"{char_id}: runtime approval requires acceptanceEvidence.")
            else:
                missing = sorted(key for key in REQUIRED_EVIDENCE if not evidence.get(key))
                if missing:
                    errors.append(f"{char_id}: missing acceptance evidence: {', '.join(missing)}.")

    if set(catalog_by_id) != set(manifest_by_id):
        missing = sorted(set(catalog_by_id) - set(manifest_by_id))
        extra = sorted(set(manifest_by_id) - set(catalog_by_id))
        if missing:
            errors.append("Manifest is missing catalog ids: " + ", ".join(missing))
        if extra:
            errors.append("Manifest has unknown ids: " + ", ".join(extra))
    for faction, expected in EXPECTED_FACTIONS.items():
        if faction_counts[faction] != expected:
            errors.append(f"Expected {expected} {faction} entries in manifest; found {faction_counts[faction]}.")
    if manifest.get("rosterContract", {}).get("total") != 34:
        errors.append("rosterContract.total must remain 34.")
    if manifest.get("rosterContract", {}).get("factions") != EXPECTED_FACTIONS:
        errors.append("rosterContract faction counts must remain 20/7/7.")
    profiles = manifest.get("profiles")
    if not isinstance(profiles, list) or len(profiles) != 3:
        errors.append("Manifest must define exactly three production profiles.")
    else:
        for profile in profiles:
            if not isinstance(profile, dict):
                errors.append("Production profile must be an object.")
                continue
            if not profile.get("requiredAnimationClips"):
                errors.append(f"Profile {profile.get('id')} has no required animation clips.")
            lods = profile.get("lods")
            if not isinstance(lods, list) or len(lods) != 4:
                errors.append(f"Profile {profile.get('id')} must define four LOD budgets.")
            elif any(int(lod.get("maxTriangles", 0)) <= 0 for lod in lods):
                errors.append(f"Profile {profile.get('id')} has an invalid LOD triangle budget.")
    return errors


def parse_glb(path: Path) -> dict:
    data = path.read_bytes()
    if len(data) < 20:
        raise ValueError("GLB is shorter than its 12-byte header and JSON chunk header.")
    magic, version, declared_length = struct.unpack_from("<4sII", data, 0)
    if magic != b"glTF":
        raise ValueError("GLB magic must be 'glTF'.")
    if version != 2:
        raise ValueError(f"Only glTF 2.0 GLB is accepted; found version {version}.")
    if declared_length != len(data):
        raise ValueError(f"GLB declared length {declared_length} does not match file size {len(data)}.")

    offset = 12
    json_chunk = None
    chunk_types: list[int] = []
    while offset < len(data):
        if offset + 8 > len(data):
            raise ValueError("Truncated GLB chunk header.")
        chunk_length, chunk_type = struct.unpack_from("<II", data, offset)
        offset += 8
        end = offset + chunk_length
        if end > len(data):
            raise ValueError("GLB chunk extends past declared file length.")
        chunk_types.append(chunk_type)
        if chunk_type == 0x4E4F534A:
            if json_chunk is not None:
                raise ValueError("GLB contains more than one JSON chunk.")
            json_chunk = data[offset:end]
        offset = end
    if offset != len(data):
        raise ValueError("GLB chunk table does not end at the declared file length.")
    if json_chunk is None:
        raise ValueError("GLB JSON chunk is missing.")
    try:
        document = json.loads(json_chunk.decode("utf-8").rstrip(" \t\r\n\x00"))
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        raise ValueError(f"GLB JSON chunk is invalid: {exc}") from exc
    if not isinstance(document, dict) or document.get("asset", {}).get("version") != "2.0":
        raise ValueError("Embedded glTF asset.version must be '2.0'.")
    document["_validation"] = {"fileBytes": len(data), "sha256": hashlib.sha256(data).hexdigest(),
                               "chunkTypes": chunk_types}
    return document


def inspect_glb(document: dict, entry: dict, profile: dict) -> list[str]:
    errors: list[str] = []
    accessors = document.get("accessors", [])
    meshes = document.get("meshes", [])
    skins = document.get("skins", [])
    animations = document.get("animations", [])
    materials = document.get("materials", [])
    if not meshes:
        errors.append("GLB contains no meshes.")
    if not skins:
        errors.append("GLB contains no skin/skeleton.")
    if not animations:
        errors.append("GLB contains no animation clips.")

    required = [str(x).casefold() for x in profile.get("requiredAnimationClips", [])]
    actual = [str(x.get("name", "")).casefold() for x in animations if isinstance(x, dict)]
    missing = [name for name in required if not any(name in clip for clip in actual)]
    if missing:
        errors.append("Missing animation clips: " + ", ".join(missing) + ".")

    joint_limit = int(profile.get("maxBones", 0))
    for index, skin in enumerate(skins):
        joints = skin.get("joints", [])
        if joint_limit and len(joints) > joint_limit:
            errors.append(f"Skin {index} has {len(joints)} joints; budget is {joint_limit}.")
        if not joints:
            errors.append(f"Skin {index} contains no joints.")

    triangle_total = 0
    for mesh_index, mesh in enumerate(meshes):
        for primitive_index, primitive in enumerate(mesh.get("primitives", [])):
            mode = primitive.get("mode", 4)
            if mode != 4:
                errors.append(f"Mesh {mesh_index} primitive {primitive_index} is not triangle topology.")
                continue
            attributes = primitive.get("attributes", {})
            for semantic in ("POSITION", "NORMAL", "TEXCOORD_0"):
                if semantic not in attributes:
                    errors.append(f"Mesh {mesh_index} primitive {primitive_index} missing {semantic}.")
            if "TANGENT" not in attributes:
                errors.append(f"Mesh {mesh_index} primitive {primitive_index} missing TANGENT.")
            accessor_index = primitive.get("indices", attributes.get("POSITION"))
            if not isinstance(accessor_index, int) or accessor_index < 0 or accessor_index >= len(accessors):
                errors.append(f"Mesh {mesh_index} primitive {primitive_index} has an invalid index/position accessor.")
                continue
            count = int(accessors[accessor_index].get("count", 0))
            if count <= 0 or count % 3:
                errors.append(f"Mesh {mesh_index} primitive {primitive_index} has invalid triangle index count {count}.")
            triangle_total += max(0, count // 3)
            if "JOINTS_1" in attributes or "WEIGHTS_1" in attributes:
                errors.append(f"Mesh {mesh_index} primitive {primitive_index} uses more than four skin influence channels.")

    if not triangle_total:
        errors.append("GLB triangle count could not be measured.")
    max_lod0 = int(profile.get("lods", [{}])[0].get("maxTriangles", 0))
    if max_lod0 and triangle_total > max_lod0:
        errors.append(f"GLB source triangle count {triangle_total} exceeds LOD0 budget {max_lod0}.")

    for index, material in enumerate(materials):
        pbr = material.get("pbrMetallicRoughness", {})
        textures = {
            "BaseColor": pbr.get("baseColorTexture"),
            "MetallicRoughness": pbr.get("metallicRoughnessTexture"),
            "Normal": material.get("normalTexture"),
            "Occlusion": material.get("occlusionTexture"),
        }
        missing_maps = [name for name, value in textures.items() if value is None]
        if missing_maps:
            errors.append(f"Material {index} missing glTF PBR maps: {', '.join(missing_maps)}.")
    if not materials:
        errors.append("GLB contains no materials.")
    return errors


def audit_project(root: Path, strict_assets: bool = False) -> dict:
    catalog_file = root / CATALOG_PATH
    manifest_file = root / MANIFEST_PATH
    if not catalog_file.is_file():
        raise FileNotFoundError(f"Missing {CATALOG_PATH}")
    if not manifest_file.is_file():
        raise FileNotFoundError(f"Missing {MANIFEST_PATH}")
    catalog = json.loads(catalog_file.read_text(encoding="utf-8"))
    manifest = json.loads(manifest_file.read_text(encoding="utf-8"))
    errors = validate_documents(catalog, manifest)
    warnings: list[str] = []
    profile_by_id = {p["id"]: p for p in manifest.get("profiles", []) if isinstance(p, dict) and p.get("id")}
    counts = {stage: 0 for stage in VALID_STAGES}
    sources: list[dict] = []
    prefabs_present = 0
    external_candidates = 0

    for entry in manifest.get("entries", []):
        if not isinstance(entry, dict):
            continue
        char_id = entry.get("id", "<missing-id>")
        stage = entry.get("productionStatus", "<invalid>")
        if stage in counts:
            counts[stage] += 1
        source_path = root / str(entry.get("sourceModelPath", ""))
        prefab_path = root / str(entry.get("prefabPath", ""))
        source_exists = source_path.is_file()
        prefab_exists = prefab_path.is_file()
        if prefab_exists:
            prefabs_present += 1

        if stage == "candidate_external_unreviewed":
            external_candidates += 1
            if source_exists:
                errors.append(f"{char_id}: local source exists but stage still says candidate_external_unreviewed.")
            else:
                warnings.append(f"{char_id}: external candidate remains unreviewed and is not counted as imported.")
        elif stage == "design_only":
            if source_exists:
                errors.append(f"{char_id}: source GLB exists but stage still says design_only; update intake status.")
            else:
                warnings.append(f"{char_id}: design only; no local source GLB.")
        elif STAGE_ORDER.get(stage, -1) >= STAGE_ORDER["source_imported"]:
            if not source_exists:
                errors.append(f"{char_id}: stage {stage} requires a local source GLB.")
            else:
                profile = profile_by_id.get(entry.get("profile"))
                if profile is None:
                    errors.append(f"{char_id}: unknown production profile.")
                else:
                    try:
                        document = parse_glb(source_path)
                        source_errors = inspect_glb(document, entry, profile)
                        for error in source_errors:
                            errors.append(f"{char_id}: {error}")
                        sources.append({
                            "id": char_id,
                            "bytes": document["_validation"]["fileBytes"],
                            "sha256": document["_validation"]["sha256"],
                            "glbVersion": "2.0",
                            "stage": stage,
                        })
                    except (OSError, ValueError) as exc:
                        errors.append(f"{char_id}: invalid GLB source: {exc}")
            if STAGE_ORDER.get(stage, -1) >= STAGE_ORDER["prefab_built"] and not prefab_exists:
                errors.append(f"{char_id}: stage {stage} requires prefab {entry.get('prefabPath')}.")
        if stage == "runtime_approved":
            provenance = entry.get("provenance", {})
            if provenance.get("licenseState") != "cleared":
                errors.append(f"{char_id}: runtime-approved asset does not have cleared provenance.")
        if strict_assets and stage != "runtime_approved":
            errors.append(f"{char_id}: strict asset gate requires runtime_approved; current stage is {stage}.")

    report = {
        "passed": not errors,
        "strictAssets": strict_assets,
        "catalog": CATALOG_PATH.as_posix(),
        "manifest": MANIFEST_PATH.as_posix(),
        "definitions": len(catalog.get("entries", [])),
        "manifestEntries": len(manifest.get("entries", [])),
        "stages": counts,
        "localSourceModels": len(sources),
        "localPrefabFiles": prefabs_present,
        "externalCandidatesNotCounted": external_candidates,
        "sourceModels": sources,
        "errors": errors,
        "warnings": warnings,
    }
    if strict_assets and (len(sources) != 34 or prefabs_present != 34 or counts.get("runtime_approved") != 34):
        report["passed"] = False
        report["errors"].append("Strict completion gate requires 34 source GLBs, 34 prefabs and 34 runtime approvals.")
    return report


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--strict-assets", action="store_true",
                        help="Fail until all 34 assets have passed the runtime acceptance gate.")
    parser.add_argument("--json-out", type=Path, help="Optional JSON report output path.")
    args = parser.parse_args()
    try:
        report = audit_project(args.root, strict_assets=args.strict_assets)
    except (OSError, UnicodeError, json.JSONDecodeError, ValueError) as exc:
        print(f"ERROR: {exc}", file=sys.stderr)
        return 2
    rendered = json.dumps(report, indent=2, ensure_ascii=False)
    print(rendered)
    if args.json_out:
        args.json_out.parent.mkdir(parents=True, exist_ok=True)
        args.json_out.write_text(rendered + "\n", encoding="utf-8")
    return 0 if report["passed"] else 1


if __name__ == "__main__":
    raise SystemExit(main())
