#!/usr/bin/env python3
"""Validate the authored 15-mission environment and contextual-loot production contract."""
from __future__ import annotations

import json
import math
import re
import sys
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[1]
ENVIRONMENT_PATH = Path("Assets/Resources/Campaign/MissionEnvironmentLayouts.json")
LOOT_PATH = Path("Assets/Resources/Campaign/LootPlacementCatalog.json")
PROFILE_PATH = Path("Assets/Resources/Campaign/MissionWorldProfiles.json")
MISSION_LAYOUTS_PATH = Path("Assets/Resources/Campaign/MissionLayouts.json")
OPENING_LAYOUT_PATH = Path("Assets/Resources/Landing.json")
CAMPAIGN_PATH = Path("Assets/Scripts/Story/CampaignContent.cs")
ACTOR_PATH = Path("Assets/Scripts/Characters/FieldActor.cs")
LANDING_PATH = Path("Assets/Scripts/World/LandingIsland.cs")
BLOCKOUT_PATH = Path("Assets/Scripts/World/CampaignMissionEnvironmentBlockout.cs")
LOOT_LIBRARY_PATH = Path("Assets/Scripts/World/CampaignLootPlacementLibrary.cs")
FACTORY_PATH = Path("Assets/Scripts/Interaction/RuntimeLootFactory.cs")
PICKUP_PATH = Path("Assets/Scripts/Interaction/WorldLootPickup.cs")
MESH_LIFETIME_PATH = Path("Assets/Scripts/World/MissionEnvironmentMeshLifetime.cs")


def load_json(root: Path, path: Path) -> Any:
    return json.loads((root / path).read_text(encoding="utf-8"))


def finite_number(value: Any) -> bool:
    return isinstance(value, (int, float)) and math.isfinite(value)


def point_segment_distance(px: float, pz: float, x1: float, z1: float, x2: float, z2: float) -> float:
    dx, dz = x2 - x1, z2 - z1
    denominator = dx * dx + dz * dz
    t = 0.0 if denominator <= 1e-9 else max(0.0, min(1.0, ((px - x1) * dx + (pz - z1) * dz) / denominator))
    return math.hypot(px - (x1 + dx * t), pz - (z1 + dz * t))


def validate_documents(
    root: Path,
    environment: dict[str, Any] | None = None,
    loot: dict[str, Any] | None = None,
) -> list[str]:
    errors: list[str] = []
    environment = environment if environment is not None else load_json(root, ENVIRONMENT_PATH)
    loot = loot if loot is not None else load_json(root, LOOT_PATH)
    profiles = load_json(root, PROFILE_PATH)
    campaign = (root / CAMPAIGN_PATH).read_text(encoding="utf-8")
    actor = (root / ACTOR_PATH).read_text(encoding="utf-8")
    landing = (root / LANDING_PATH).read_text(encoding="utf-8")
    blockout_code = (root / BLOCKOUT_PATH).read_text(encoding="utf-8")
    loot_library_code = (root / LOOT_LIBRARY_PATH).read_text(encoding="utf-8")
    factory_code = (root / FACTORY_PATH).read_text(encoding="utf-8")
    pickup_code = (root / PICKUP_PATH).read_text(encoding="utf-8")
    mesh_lifetime_code = (root / MESH_LIFETIME_PATH).read_text(encoding="utf-8")

    mission_ids = re.findall(r'new CampaignMission\("([0-9]{2}-[0-9]{2})"', campaign)
    if len(mission_ids) != 15 or len(set(mission_ids)) != 15:
        errors.append(f"Canonical campaign must contain 15 unique mission IDs; found {len(mission_ids)}.")
        return errors

    if environment.get("schemaVersion") != 1:
        errors.append("Mission environment catalogue schemaVersion must be 1.")
    if environment.get("status") != "authored_production_blockout_specification":
        errors.append("Mission environment status must explicitly identify the authored blockout state.")
    contract = environment.get("runtimeContract") or {}
    if contract.get("collisionEnabled") is not True:
        errors.append("Runtime contract must enable static collision for building walls and parked vehicles.")
    if "building wall shells" not in contract.get("collisionScope", ""):
        errors.append("Runtime contract must document the exact static collision scope.")
    for flag in ("enterableInteriors", "drivableVehicles", "gameplayInteractions"):
        if contract.get(flag) is not False:
            errors.append(f"Runtime contract must not claim unimplemented {flag}.")
    budget = contract.get("objectBudget") or {}
    for key, minimum in (("maxBuildingPlacementsPerMission", 4), ("maxVehiclePlacementsPerMission", 1),
                         ("maxPropInstancesPerMission", 20), ("maxCombinedMeshVertices", 1024)):
        if not isinstance(budget.get(key), int) or budget[key] < minimum:
            errors.append(f"Invalid or missing environment budget: {key}.")

    buildings = environment.get("buildingArchetypes", [])
    vehicles = environment.get("vehicleArchetypes", [])
    props = environment.get("propArchetypes", [])
    building_by_id = {x.get("id"): x for x in buildings if isinstance(x, dict)}
    vehicle_by_id = {x.get("id"): x for x in vehicles if isinstance(x, dict)}
    prop_by_id = {x.get("id"): x for x in props if isinstance(x, dict)}
    for label, rows, index in (("building", buildings, building_by_id),
                               ("vehicle", vehicles, vehicle_by_id), ("prop", props, prop_by_id)):
        if len(index) != len(rows) or not rows:
            errors.append(f"{label.title()} archetype IDs must be present and unique.")
    for item in buildings:
        dims = item.get("footprintMeters", [])
        if len(dims) != 2 or not all(finite_number(x) and x > 0 for x in dims):
            errors.append(f"Invalid building footprint: {item.get('id')}.")
        if not finite_number(item.get("heightMeters")) or item["heightMeters"] <= 0:
            errors.append(f"Invalid building height: {item.get('id')}.")
        if not item.get("roomPlan") or not item.get("signatureDetails"):
            errors.append(f"Building needs room and signature-detail authorship: {item.get('id')}.")
        if item.get("interiorStatus") != "layout_authored_not_yet_enterable":
            errors.append(f"Building interior implementation status is overstated: {item.get('id')}.")
    for item in vehicles:
        dims = item.get("dimensionsMeters", [])
        if len(dims) != 3 or not all(finite_number(x) and x > 0 for x in dims):
            errors.append(f"Invalid vehicle dimensions: {item.get('id')}.")
        if item.get("drivable") is not False or item.get("interactable") is not False:
            errors.append(f"Vehicle must remain a non-drivable environment silhouette: {item.get('id')}.")
    for item in props:
        dims = item.get("dimensionsMeters", [])
        if len(dims) != 3 or not all(finite_number(x) and x > 0 for x in dims):
            errors.append(f"Invalid prop dimensions: {item.get('id')}.")
        if item.get("collision") is not False:
            errors.append(f"Set-dressing props must not silently add collision: {item.get('id')}.")

    missions = environment.get("missions", [])
    environment_ids = [x.get("missionId") for x in missions if isinstance(x, dict)]
    if environment_ids != mission_ids:
        errors.append("Environment mission order/IDs must exactly match CampaignContent.cs.")
    if len(missions) != 15:
        errors.append(f"Expected 15 mission environment layouts; found {len(missions)}.")

    zone_ids: set[str] = set()
    environment_profiles_by_id = {x.get("missionId"): x for x in profiles.get("profiles", [])}
    for mission in missions:
        mission_id = mission.get("missionId", "unknown")
        zones = mission.get("zones", [])
        if mission.get("zoneCount") != len(zones) or len(zones) < 4:
            errors.append(f"{mission_id}: zoneCount must match at least four authored zones.")
        profile = environment_profiles_by_id.get(mission_id, {})
        world_width = profile.get("widthMeters", 36) if profile.get("applyRuntimeScale") else 36
        world_length = profile.get("lengthMeters", 288) if profile.get("applyRuntimeScale") else 288
        placed_buildings: list[dict[str, Any]] = []
        placed_vehicles: list[dict[str, Any]] = []
        building_count = vehicle_count = prop_count = 0
        for zone in zones:
            zone_id = zone.get("zoneId", "")
            if not zone_id or zone_id in zone_ids:
                errors.append(f"{mission_id}: missing or duplicate zone ID {zone_id!r}.")
            zone_ids.add(zone_id)
            center = zone.get("centerNormalized") or {}
            if not (finite_number(center.get("u")) and finite_number(center.get("v")) and
                    0.02 <= center["u"] <= 0.98 and 0.02 <= center["v"] <= 0.98):
                errors.append(f"{mission_id}/{zone_id}: normalized centre is outside safe map bounds.")
            if not finite_number(zone.get("radiusMeters")) or not 5 <= zone["radiusMeters"] <= 120:
                errors.append(f"{mission_id}/{zone_id}: invalid zone radius.")
            for key in ("traversalRole", "tacticalRole", "narrativeBeat", "lightingProfile", "audioProfile"):
                if not zone.get(key):
                    errors.append(f"{mission_id}/{zone_id}: missing authored {key}.")
            if len(zone.get("humanTraces", [])) < 2:
                errors.append(f"{mission_id}/{zone_id}: add at least two specific human-life traces.")
            if len(zone.get("propGroups", [])) < 2:
                errors.append(f"{mission_id}/{zone_id}: add at least two set-dressing groups.")

            for placement in zone.get("buildingPlacements", []):
                building_count += 1
                if placement.get("archetypeId") not in building_by_id:
                    errors.append(f"{mission_id}/{zone_id}: unknown building {placement.get('archetypeId')}.")
                if not (finite_number(placement.get("u")) and finite_number(placement.get("v")) and
                        0 <= placement["u"] <= 1 and 0 <= placement["v"] <= 1):
                    errors.append(f"{mission_id}/{zone_id}: invalid building placement coordinates.")
                if not placement.get("accessIntent") or not placement.get("condition"):
                    errors.append(f"{mission_id}/{zone_id}: building needs access intent and condition.")
                archetype = building_by_id.get(placement.get("archetypeId"))
                if archetype and len(archetype.get("footprintMeters", [])) == 2 and finite_number(placement.get("u")) and finite_number(placement.get("v")) and finite_number(placement.get("yaw", 0)):
                    width, depth = archetype["footprintMeters"]
                    yaw = math.radians(float(placement.get("yaw", 0)))
                    half_x = (abs(math.cos(yaw)) * width + abs(math.sin(yaw)) * depth) * 0.5
                    half_z = (abs(math.sin(yaw)) * width + abs(math.cos(yaw)) * depth) * 0.5
                    center_x = (placement["u"] - 0.5) * world_width
                    center_z = placement["v"] * world_length
                    if center_x - half_x < -world_width * 0.5 or center_x + half_x > world_width * 0.5 or center_z - half_z < 0 or center_z + half_z > world_length:
                        errors.append(f"{mission_id}/{zone_id}: building {placement.get('archetypeId')} extends outside map bounds.")
                    placed_buildings.append({"x": center_x, "z": center_z, "hx": half_x, "hz": half_z,
                                             "id": placement.get("archetypeId"), "zone": zone_id})
            for placement in zone.get("vehiclePlacements", []):
                vehicle_count += 1
                if placement.get("archetypeId") not in vehicle_by_id:
                    errors.append(f"{mission_id}/{zone_id}: unknown vehicle {placement.get('archetypeId')}.")
                if placement.get("drivable") is not False:
                    errors.append(f"{mission_id}/{zone_id}: greybox vehicle must not be drivable.")
                if not placement.get("condition") or not placement.get("accessIntent"):
                    errors.append(f"{mission_id}/{zone_id}: vehicle needs condition and access intent.")
                archetype = vehicle_by_id.get(placement.get("archetypeId"))
                if archetype and len(archetype.get("dimensionsMeters", [])) == 3 and finite_number(placement.get("u")) and finite_number(placement.get("v")) and finite_number(placement.get("yaw", 0)):
                    length, width, _height = archetype["dimensionsMeters"]
                    yaw = math.radians(float(placement.get("yaw", 0)))
                    half_x = (abs(math.cos(yaw)) * width + abs(math.sin(yaw)) * length) * 0.5
                    half_z = (abs(math.sin(yaw)) * width + abs(math.cos(yaw)) * length) * 0.5
                    center_x = (placement["u"] - 0.5) * world_width
                    center_z = placement["v"] * world_length
                    if center_x - half_x < -world_width * 0.5 or center_x + half_x > world_width * 0.5 or center_z - half_z < 0 or center_z + half_z > world_length:
                        errors.append(f"{mission_id}/{zone_id}: vehicle {placement.get('archetypeId')} extends outside map bounds.")
                    placed_vehicles.append({"x": center_x, "z": center_z, "hx": half_x, "hz": half_z,
                                            "id": placement.get("archetypeId"), "zone": zone_id})
            for group in zone.get("propGroups", []):
                if group.get("archetypeId") not in prop_by_id:
                    errors.append(f"{mission_id}/{zone_id}: unknown prop {group.get('archetypeId')}.")
                count = group.get("count")
                if not isinstance(count, int) or not 1 <= count <= 32:
                    errors.append(f"{mission_id}/{zone_id}: prop group count outside 1-32.")
                else:
                    prop_count += count
                if not group.get("distribution") or not group.get("placementNote"):
                    errors.append(f"{mission_id}/{zone_id}: prop group lacks placement logic.")
        if building_count < 4 or building_count > budget.get("maxBuildingPlacementsPerMission", 0):
            errors.append(f"{mission_id}: building placement count {building_count} violates its budget.")
        if vehicle_count > budget.get("maxVehiclePlacementsPerMission", 0):
            errors.append(f"{mission_id}: vehicle placement count {vehicle_count} violates its budget.")
        if prop_count > budget.get("maxPropInstancesPerMission", 0):
            errors.append(f"{mission_id}: prop count {prop_count} violates its budget.")
        for i, first in enumerate(placed_buildings):
            for second in placed_buildings[i + 1:]:
                if abs(first["x"] - second["x"]) < first["hx"] + second["hx"] - 0.5 and abs(first["z"] - second["z"]) < first["hz"] + second["hz"] - 0.5:
                    errors.append(f"{mission_id}: building footprints overlap: {first['id']} / {second['id']}.")
            for vehicle in placed_vehicles:
                if abs(first["x"] - vehicle["x"]) < first["hx"] + vehicle["hx"] - 0.25 and abs(first["z"] - vehicle["z"]) < first["hz"] + vehicle["hz"] - 0.25:
                    errors.append(f"{mission_id}: vehicle {vehicle['id']} overlaps building {first['id']}.")
        for i, first in enumerate(placed_vehicles):
            for second in placed_vehicles[i + 1:]:
                if abs(first["x"] - second["x"]) < first["hx"] + second["hx"] - 0.25 and abs(first["z"] - second["z"]) < first["hz"] + second["hz"] - 0.25:
                    errors.append(f"{mission_id}: vehicle footprints overlap: {first['id']} / {second['id']}.")

    if "CampaignMissionEnvironmentBlockout.Build" not in landing:
        errors.append("LandingIsland does not build the authored mission environment blockout.")
    if "CampaignLootPlacementLibrary.SpawnForMission" not in landing:
        errors.append("LandingIsland does not spawn mission-specific contextual loot.")
    for token in ("CombineMeshes", "IndexFormat.UInt32", "ShadowCastingMode.Off", "StableHash",
                  "MeshCollider", "NavMeshBuildSourceShape.Mesh", "AddBoxBoth", "area = 1"):
        if token not in blockout_code:
            errors.append(f"Environment blockout is missing required bounded/deterministic behavior: {token}.")
    if "MissionEnvironmentMeshLifetime" not in blockout_code or "Release(ownedCollisionMesh)" not in mesh_lifetime_code:
        errors.append("Generated visual/collision meshes must be released with their mission scene.")
    if "RuntimeLootFactory.CreateCatalogPickup" not in loot_library_code:
        errors.append("Loot library is not connected to the existing runtime pickup factory.")
    if "PickupAnimationFamily" not in pickup_code or "TryCollectWorldLoot" not in pickup_code:
        errors.append("World pickups must preserve item-specific cue metadata and the stable save collection path.")
    if "CreateCatalogPickup" not in factory_code:
        errors.append("Runtime loot factory is missing catalogue-driven pickup visuals.")

    if loot.get("schemaVersion") != 1:
        errors.append("Loot catalogue schemaVersion must be 1.")
    rules = loot.get("placementRules") or {}
    for key in ("minEnemyPatrolClearanceM", "minObjectiveClearanceM", "minLootSpacingM"):
        if not finite_number(rules.get(key)) or rules[key] <= 0:
            errors.append(f"Loot placement rule {key} must be a positive finite number.")
    item_rows = loot.get("itemArchetypes", [])
    item_by_id = {x.get("itemId"): x for x in item_rows if isinstance(x, dict)}
    if len(item_by_id) != len(item_rows) or not item_rows:
        errors.append("Loot item archetype IDs must be present and unique.")
    registered_items = set(re.findall(r'Inventory\.RegisterDefinition\("([^"]+)"', actor))
    for item in item_rows:
        item_id = item.get("itemId")
        dims = item.get("dimensionsM", [])
        if not item_id or item_id not in registered_items:
            errors.append(f"Loot archetype is not registered in FieldActor inventory: {item_id}.")
        if len(dims) != 3 or not all(finite_number(x) and x > 0 for x in dims):
            errors.append(f"Loot archetype dimensions are invalid: {item_id}.")
        if not finite_number(item.get("unitMassKg")) or item["unitMassKg"] <= 0:
            errors.append(f"Loot archetype mass is invalid: {item_id}.")
        if not item.get("pickupAnimation") or not item.get("silhouette") or not item.get("material"):
            errors.append(f"Loot archetype lacks physical/pickup detail: {item_id}.")

    loot_missions = loot.get("missions", [])
    loot_ids = [x.get("missionId") for x in loot_missions if isinstance(x, dict)]
    if loot_ids != mission_ids:
        errors.append("Loot mission order/IDs must exactly match CampaignContent.cs.")
    if len(loot_missions) != 15:
        errors.append(f"Expected loot placements for 15 missions; found {len(loot_missions)}.")
    profiles_by_id = {x.get("missionId"): x for x in profiles.get("profiles", [])}
    mission_world_data = {"01-01": load_json(root, OPENING_LAYOUT_PATH)}
    for entry in load_json(root, MISSION_LAYOUTS_PATH).get("layouts", []):
        mission_world_data[entry.get("missionId")] = entry.get("data") or {}
    all_pickup_ids: set[str] = set()
    for mission in loot_missions:
        mission_id = mission.get("missionId", "unknown")
        placements = mission.get("placements", [])
        maximum = rules.get("maxPickupsPerMission", 8)
        if not isinstance(maximum, int) or not 3 <= len(placements) <= maximum:
            errors.append(f"{mission_id}: expected 3-{maximum} authored loot placements.")
        profile = profiles_by_id.get(mission_id, {})
        scale_x = profile.get("widthMeters", 36) / 36 if profile.get("applyRuntimeScale") else 1.0
        scale_z = profile.get("lengthMeters", 288) / 288 if profile.get("applyRuntimeScale") else 1.0
        world_points: list[tuple[float, float, str]] = []
        for placement in placements:
            pickup_id = placement.get("pickupId", "")
            if not pickup_id or pickup_id in all_pickup_ids:
                errors.append(f"{mission_id}: missing or duplicate stable pickup ID {pickup_id!r}.")
            all_pickup_ids.add(pickup_id)
            if placement.get("itemId") not in item_by_id:
                errors.append(f"{mission_id}/{pickup_id}: unknown item archetype.")
            if not isinstance(placement.get("quantity"), int) or placement["quantity"] < 1:
                errors.append(f"{mission_id}/{pickup_id}: quantity must be positive.")
            if not (finite_number(placement.get("x")) and finite_number(placement.get("z")) and
                    -18 <= placement["x"] <= 18 and 0 <= placement["z"] <= 283):
                errors.append(f"{mission_id}/{pickup_id}: position is outside legacy mission coordinates.")
            dims = placement.get("containerDimensionsM", [])
            if len(dims) != 3 or not all(finite_number(x) and x > 0 for x in dims):
                errors.append(f"{mission_id}/{pickup_id}: invalid physical container dimensions.")
            if placement.get("animation") not in {"Pickup_CompactCase", "Pickup_Magazine", "Pickup_SmallItem", "Pickup_Evidence"}:
                errors.append(f"{mission_id}/{pickup_id}: unknown pickup animation family.")
            for key in ("placement", "visibility", "enemyRisk", "rewardRole"):
                if not placement.get(key):
                    errors.append(f"{mission_id}/{pickup_id}: missing contextual field {key}.")
            if placement.get("enemyRisk") not in {"low", "medium", "high"}:
                errors.append(f"{mission_id}/{pickup_id}: invalid enemy-risk label.")
            if finite_number(placement.get("x")) and finite_number(placement.get("z")):
                world_x, world_z = placement["x"] * scale_x, placement["z"] * scale_z
                world_points.append((world_x, world_z, pickup_id))
                world_data = mission_world_data.get(mission_id, {})
                for target in world_data.get("targets", []):
                    if finite_number(target.get("x")) and finite_number(target.get("z")):
                        target_x, target_z = target["x"] * scale_x, target["z"] * scale_z
                        distance = math.hypot(world_x - target_x, world_z - target_z)
                        if distance + 1e-4 < float(rules.get("minObjectiveClearanceM", 0)):
                            errors.append(f"{mission_id}/{pickup_id}: too close to objective {target.get('id')} ({distance:.2f} m).")
                for patrol in world_data.get("enemies", []):
                    if all(finite_number(patrol.get(key)) for key in ("x", "z", "x2", "z2")):
                        distance = point_segment_distance(world_x, world_z,
                            patrol["x"] * scale_x, patrol["z"] * scale_z,
                            patrol["x2"] * scale_x, patrol["z2"] * scale_z)
                        if distance + 1e-4 < float(rules.get("minEnemyPatrolClearanceM", 0)):
                            errors.append(f"{mission_id}/{pickup_id}: too close to patrol {patrol.get('id')} ({distance:.2f} m).")
        minimum = float(rules.get("minLootSpacingM", 0))
        for i, first in enumerate(world_points):
            for second in world_points[i + 1:]:
                distance = math.hypot(first[0] - second[0], first[1] - second[1])
                if distance + 1e-4 < minimum:
                    errors.append(f"{mission_id}: loot spacing below {minimum} m between {first[2]} and {second[2]}.")

    return errors


def main() -> int:
    try:
        errors = validate_documents(ROOT)
    except (OSError, json.JSONDecodeError, KeyError, TypeError) as exc:
        print(f"MISSION ENVIRONMENT VALIDATION FAILED: {exc}", file=sys.stderr)
        return 1
    if errors:
        for error in errors:
            print(f"ERROR: {error}", file=sys.stderr)
        return 1
    environment = load_json(ROOT, ENVIRONMENT_PATH)
    loot = load_json(ROOT, LOOT_PATH)
    zone_count = sum(len(m["zones"]) for m in environment["missions"])
    buildings = sum(len(z["buildingPlacements"]) for m in environment["missions"] for z in m["zones"])
    vehicles = sum(len(z["vehiclePlacements"]) for m in environment["missions"] for z in m["zones"])
    props = sum(g["count"] for m in environment["missions"] for z in m["zones"] for g in z["propGroups"])
    pickups = sum(len(m["placements"]) for m in loot["missions"])
    print(f"Mission environment: PASS — 15 missions, {zone_count} zones, "
          f"{len(environment['buildingArchetypes'])} building archetypes / {buildings} placements, "
          f"{len(environment['vehicleArchetypes'])} vehicle archetypes / {vehicles} placements, "
          f"{len(environment['propArchetypes'])} prop archetypes / {props} set-dressing placements.")
    print(f"Contextual loot: PASS — {len(loot['itemArchetypes'])} item archetypes, {pickups} stable pickups, "
          "all inventory IDs registered and all 15 mission maps covered.")
    print("Runtime contract: PASS — combined non-colliding greybox mesh, deterministic prop scatter, "
          "existing save-backed pickup flow, explicit non-enterable/non-drivable status.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
