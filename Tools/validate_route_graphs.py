#!/usr/bin/env python3
"""Validate DEAD-EARTH Route Graph authoring fixtures against canonical campaign data.

Standard-library only. Run from repository root:
    python3 Tools/validate_route_graphs.py
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

EXPECTED_MISSIONS = ("01-01", "01-02", "01-03")
MISSION_RE = re.compile(
    r'new CampaignMission\("(?P<id>\d{2}-\d{2})".*?new\[\]\s*\{(?P<objectives>[^}]*)\}',
    re.DOTALL,
)
STRING_RE = re.compile(r'"([^"]+)"')


def load_json(path: Path):
    with path.open("r", encoding="utf-8") as handle:
        return json.load(handle)


def campaign_objectives(source: str) -> dict[str, list[str]]:
    result = {}
    for match in MISSION_RE.finditer(source):
        result[match.group("id")] = STRING_RE.findall(match.group("objectives"))
    return result


def point_in_bounds(point: dict, label: str, errors: list[str]):
    if not isinstance(point, dict) or set(point) != {"x", "z"}:
        errors.append(f"{label}: point must contain exactly x and z")
        return
    x, z = point["x"], point["z"]
    if not isinstance(x, (int, float)) or not -18 <= x <= 18:
        errors.append(f"{label}: x outside legacy bounds [-18, 18]")
    if not isinstance(z, (int, float)) or not 0 <= z <= 288:
        errors.append(f"{label}: z outside legacy bounds [0, 288]")


def validate_graph(graph: dict, mission_id: str, objectives: list[str],
                   spatial: dict, profile: dict) -> list[str]:
    errors = []
    prefix = f"{mission_id}: "
    if graph.get("schemaVersion") != 1:
        errors.append(prefix + "schemaVersion must be 1")
    if graph.get("graphId") != f"route.{mission_id}" or graph.get("missionId") != mission_id:
        errors.append(prefix + "graph identity mismatch")
    if graph.get("coordinateSpace") != "mission-layout-local-xz-v1":
        errors.append(prefix + "unsupported coordinateSpace")
    contract = graph.get("coordinateContract", {})
    if contract != {
        "xMin": -18, "xMax": 18, "zMin": 0, "zMax": 288,
        "yPolicy": "height_owned_by_scene_adapter",
        "transformOwner": "mission-root-transform",
        "applyMissionWorldProfileScaleAgain": False,
    }:
        errors.append(prefix + "coordinate contract drift or double-scale risk")
    source = graph.get("sourceBindings", {})
    expected_spatial = ("Assets/Resources/Landing.json" if mission_id == "01-01"
                        else "Assets/Resources/Campaign/MissionLayouts.json")
    if source.get("spatialData") != expected_spatial:
        errors.append(prefix + "spatial source binding mismatch")
    if source.get("profileRuntimeScale") is not profile.get("applyRuntimeScale"):
        errors.append(prefix + "profile scale policy mismatch")
    activation = graph.get("activation", {})
    if activation.get("runtimeEnabled") is not False:
        errors.append(prefix + "unverified graph must remain runtime-disabled")

    nodes = graph.get("nodes", [])
    node_ids = [n.get("id") for n in nodes]
    if len(node_ids) != len(set(node_ids)):
        errors.append(prefix + "duplicate node IDs")
    objective_ids = [n.get("objectiveId") for n in nodes]
    if objective_ids != objectives:
        errors.append(prefix + "node objective IDs/order do not exactly match CampaignContent")
    target_by_id = {t.get("id"): t for t in spatial.get("targets", [])}
    for node in nodes:
        objective_id = node.get("objectiveId")
        target = target_by_id.get(objective_id)
        if target is None:
            errors.append(prefix + f"objective target missing from spatial source: {objective_id}")
            continue
        point_in_bounds(node.get("localPosition"), f"{mission_id}/{node.get('id')}", errors)
        if node.get("localPosition") != {"x": target.get("x"), "z": target.get("z")}:
            errors.append(prefix + f"coordinate mismatch for {objective_id}")
        binding = node.get("spatialBinding", {})
        if binding.get("sourceRecordId") != objective_id:
            errors.append(prefix + f"spatial binding mismatch for {objective_id}")

    edge_ids = [e.get("id") for e in graph.get("edges", [])]
    if len(edge_ids) != len(set(edge_ids)):
        errors.append(prefix + "duplicate edge IDs")
    known_nodes = set(node_ids)
    for edge in graph.get("edges", []):
        if edge.get("fromNodeId") not in known_nodes or edge.get("toNodeId") not in known_nodes:
            errors.append(prefix + f"edge references unknown node: {edge.get('id')}")
        if edge.get("fromNodeId") == edge.get("toNodeId"):
            errors.append(prefix + f"self-loop is not allowed in authored candidate edge: {edge.get('id')}")
        if edge.get("validationState") != "unverified" or edge.get("runtimeEnabled") is not False:
            errors.append(prefix + f"unverified edge must be disabled: {edge.get('id')}")
        if edge.get("geometryBinding") is not None:
            errors.append(prefix + f"fixture must not invent scene geometry: {edge.get('id')}")

    patrol_ids = set()
    patrol_by_id = {p.get("id"): p for p in spatial.get("enemies", [])}
    for patrol in graph.get("threatBindings", []):
        pid = patrol.get("patrolId")
        if pid in patrol_ids:
            errors.append(prefix + f"duplicate threat binding: {pid}")
        patrol_ids.add(pid)
        source_patrol = patrol_by_id.get(pid)
        if source_patrol is None:
            errors.append(prefix + f"patrol missing from spatial source: {pid}")
            continue
        expected_start = {"x": source_patrol["x"], "z": source_patrol["z"]}
        expected_end = {"x": source_patrol["x2"], "z": source_patrol["z2"]}
        if patrol.get("routeStart") != expected_start or patrol.get("routeEnd") != expected_end:
            errors.append(prefix + f"patrol coordinate mismatch: {pid}")
        point_in_bounds(patrol.get("routeStart"), f"{mission_id}/{pid}/start", errors)
        point_in_bounds(patrol.get("routeEnd"), f"{mission_id}/{pid}/end", errors)
    return errors


def validate_repository(root: Path) -> list[str]:
    errors = []
    campaign_path = root / "Assets/Scripts/Story/CampaignContent.cs"
    layout_path = root / "Assets/Resources/Campaign/MissionLayouts.json"
    landing_path = root / "Assets/Resources/Landing.json"
    profile_path = root / "Assets/Resources/Campaign/MissionWorldProfiles.json"
    campaign = campaign_objectives(campaign_path.read_text(encoding="utf-8"))
    landing = load_json(landing_path)
    layouts = load_json(layout_path)
    profiles = load_json(profile_path)
    if layouts.get("schemaVersion") != 1 or profiles.get("schemaVersion") != 1:
        return ["Canonical mission data schema version mismatch"]
    for mission_id in EXPECTED_MISSIONS:
        objectives = campaign.get(mission_id)
        if not objectives:
            errors.append(f"{mission_id}: mission/objective definition not found in CampaignContent.cs")
            continue
        if mission_id == "01-01":
            spatial = landing
        else:
            entry = next((x for x in layouts.get("layouts", [])
                          if x.get("missionId") == mission_id), None)
            if entry is None:
                errors.append(f"{mission_id}: mission layout missing")
                continue
            spatial = entry.get("data", {})
        profile = next((x for x in profiles.get("profiles", [])
                        if x.get("missionId") == mission_id), None)
        if profile is None:
            errors.append(f"{mission_id}: world profile missing")
            continue
        graph_path = root / f"Assets/Resources/RouteGraphs/{mission_id.replace('-', '')}.json"
        if not graph_path.exists():
            errors.append(f"{mission_id}: route graph fixture missing")
            continue
        graph = load_json(graph_path)
        errors.extend(validate_graph(graph, mission_id, objectives, spatial, profile))
    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    args = parser.parse_args()
    errors = validate_repository(args.root)
    if errors:
        print("Route Graph validation FAILED:")
        for error in errors:
            print(f" - {error}")
        return 1
    print("Route Graph validation PASSED: 3 mission fixtures match canonical objectives, coordinates, patrols and scale policy.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
